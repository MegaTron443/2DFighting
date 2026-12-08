using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

public enum ModFilterMode
{
    VanillaOnly,
    VanillaAndMods,
    ModsOnly
}

public class ModManager
{
    public string BaseDir => AppDomain.CurrentDomain.BaseDirectory;
    public string ModsDir => Path.Combine(BaseDir, "Mods");
    public string CacheDir => Path.Combine(BaseDir, "Cache");
    public string ExtractedModsCacheDir => Path.Combine(CacheDir, "Mods");

    private readonly List<string> _contentRoots = new();
    private readonly Dictionary<string, ulong> _rootWorkshopIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<ulong, string> _workshopRoots = new();

    private readonly Dictionary<string, string> _characterScripts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _vanillaCharacterScripts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _vanillaCharacterHashes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _modCharacterScripts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ulong> _characterWorkshopIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<ulong, List<string>> _workshopCharacters = new();

    private readonly Dictionary<ModFilterMode, string[]> _filteredFightersCache = new();
    private int _filteredCacheVersion = -1;

    private ModFilterMode _activeModFilter = ModFilterMode.VanillaAndMods;

    public IReadOnlyList<string> ContentRoots => _contentRoots;
    public IReadOnlyDictionary<string, string> CharacterScripts => _characterScripts;
    public IReadOnlyDictionary<string, string> VanillaCharacterHashes => _vanillaCharacterHashes;
    public string[] AvailableFighters { get; private set; } = Array.Empty<string>();
    public int CatalogVersion { get; private set; } = 0;
    private SteamWrapper SteamWrapper;

    public ModFilterMode ActiveModFilter
    {
        get => _activeModFilter;
        set
        {
            if (_activeModFilter != value)
            {
                _activeModFilter = value;
                CatalogVersion++;
            }
        }
    }

    public ModManager(SteamWrapper steamWrapper)
    {
        SteamWrapper = steamWrapper;
    }

    public void Initialize()
    {
        Directory.CreateDirectory(ModsDir);
        Directory.CreateDirectory(CacheDir);
        Directory.CreateDirectory(ExtractedModsCacheDir);

        _contentRoots.Clear();
        _rootWorkshopIds.Clear();
        _workshopRoots.Clear();
        _characterScripts.Clear();
        _vanillaCharacterScripts.Clear();
        _vanillaCharacterHashes.Clear();
        _modCharacterScripts.Clear();
        _characterWorkshopIds.Clear();
        _workshopCharacters.Clear();

        foreach (string zipPath in Directory.GetFiles(ModsDir, "*.zip", SearchOption.TopDirectoryOnly))
        {
            SyncZipMod(zipPath);
        }

        foreach (string dir in Directory.GetDirectories(ModsDir))
        {
            string dirName = Path.GetFileName(dir);
            if (dirName.Equals("Assets", StringComparison.OrdinalIgnoreCase) ||
                dirName.Equals("Scripts", StringComparison.OrdinalIgnoreCase) ||
                dirName.Equals("Characters", StringComparison.OrdinalIgnoreCase))
            {
                if (!_contentRoots.Contains(ModsDir))
                    _contentRoots.Add(ModsDir);
            }
            else
            {
                _contentRoots.Add(dir);
            }
        }

        _contentRoots.Add(BaseDir);

        DiscoverCharacters();

        if (SteamWrapper.SteamManager.IsInitialized)
        {
            SteamWrapper.SteamWorkshopManager.RefreshSubscribedItems();
        }
    }

    private void SyncZipMod(string zipPath)
    {
        try
        {
            string modName = Path.GetFileNameWithoutExtension(zipPath);
            string extractDir = Path.Combine(ExtractedModsCacheDir, modName);
            string hashFile = Path.Combine(extractDir, ".modhash");

            string currentHash = ComputeFileHash(zipPath);
            bool needsExtract = true;

            if (Directory.Exists(extractDir) && File.Exists(hashFile))
            {
                string cachedHash = File.ReadAllText(hashFile).Trim();
                if (string.Equals(cachedHash, currentHash, StringComparison.OrdinalIgnoreCase))
                {
                    needsExtract = false;
                }
            }

            if (needsExtract)
            {
                if (Directory.Exists(extractDir))
                    Directory.Delete(extractDir, recursive: true);

                Directory.CreateDirectory(extractDir);
                ExtractZipCrossPlatform(zipPath, extractDir);
                File.WriteAllText(hashFile, currentHash);

                DiagnosticsLogger.LogSilentIssueOnce(
                    $"mod_extracted_{modName}",
                    $"Extracted mod archive '{Path.GetFileName(zipPath)}' to Cache/Mods/{modName} (Hash: {currentHash[..8]}).",
                    LogSeverity.Info
                );
            }

            // Handle zips that have a single top-level wrapper folder (e.g. MyMod.zip/MyMod/Scripts/...)
            string effectiveRoot = ResolveEffectiveModRoot(extractDir);
            _contentRoots.Add(effectiveRoot);
        }
        catch (Exception ex)
        {
            DiagnosticsLogger.LogSilentIssueOnce(
                $"mod_zip_err_{zipPath}",
                $"Failed to load mod zip '{Path.GetFileName(zipPath)}': {ex.Message}",
                LogSeverity.Error
            );
        }
    }

    private string ResolveEffectiveModRoot(string extractDir)
    {
        if (Directory.Exists(Path.Combine(extractDir, "Scripts")) ||
            Directory.Exists(Path.Combine(extractDir, "Assets")) ||
            Directory.Exists(Path.Combine(extractDir, "Characters")))
        {
            return extractDir;
        }

        string[] subDirs = Directory.GetDirectories(extractDir);
        if (subDirs.Length == 1)
        {
            return subDirs[0];
        }

        return extractDir;
    }

    private void DiscoverCharacters()
    {
        _characterScripts.Clear();
        _vanillaCharacterScripts.Clear();
        _vanillaCharacterHashes.Clear();
        _modCharacterScripts.Clear();
        _characterWorkshopIds.Clear();
        _workshopCharacters.Clear();

        string[][] scriptFolderSegments =
        {
            new[] { "Scripts", "characters" },
            new[] { "Scripts", "chars" },
            new[] { "Scripts", "lua" }
        };

        for (int i = _contentRoots.Count - 1; i >= 0; i--)
        {
            string root = _contentRoots[i];
            bool isVanillaRoot = root.Equals(BaseDir, StringComparison.OrdinalIgnoreCase);
            ulong workshopId = (!isVanillaRoot && _rootWorkshopIds.TryGetValue(root, out ulong wid)) ? wid : 0UL;

            var checkedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] segments in scriptFolderSegments)
            {
                string? folder = ResolveCaseInsensitivePath(root, segments, expectDirectory: true);
                if (folder == null || !checkedFolders.Add(folder)) continue;

                string[] luaFiles = Directory.GetFiles(folder);
                Array.Sort(luaFiles, StringComparer.OrdinalIgnoreCase);

                foreach (string luaFile in luaFiles)
                {
                    if (!luaFile.EndsWith(".lua", StringComparison.OrdinalIgnoreCase)) continue;
                    string id = Path.GetFileNameWithoutExtension(luaFile).ToLowerInvariant();
                    _characterScripts[id] = luaFile;
                    if (isVanillaRoot)
                    {
                        _vanillaCharacterScripts[id] = luaFile;
                        _characterWorkshopIds[id] = 0UL;
                        try
                        {
                            _vanillaCharacterHashes[id] = ComputeStringHash(File.ReadAllText(luaFile));
                        }
                        catch
                        {
                        }
                    }
                    else
                    {
                        _modCharacterScripts[id] = luaFile;
                        _characterWorkshopIds[id] = workshopId;
                    }

                    if (workshopId != 0UL)
                    {
                        if (!_workshopCharacters.TryGetValue(workshopId, out List<string>? charList))
                        {
                            charList = new List<string>();
                            _workshopCharacters[workshopId] = charList;
                        }
                        if (!charList.Contains(id, StringComparer.OrdinalIgnoreCase))
                            charList.Add(id);
                    }
                }
            }
        }

        AvailableFighters = _characterScripts.Keys
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        CatalogVersion++;
    }

    public bool RegisterWorkshopDirectory(ulong workshopId, string installFolder)
    {
        if (workshopId == 0UL || string.IsNullOrWhiteSpace(installFolder) || !Directory.Exists(installFolder))
            return false;

        string effectiveRoot = ResolveEffectiveModRoot(installFolder);
        if (_workshopRoots.TryGetValue(workshopId, out string? oldRoot) &&
            !string.Equals(oldRoot, effectiveRoot, StringComparison.OrdinalIgnoreCase))
        {
            _contentRoots.RemoveAll(r => string.Equals(r, oldRoot, StringComparison.OrdinalIgnoreCase));
            _rootWorkshopIds.Remove(oldRoot);
        }

        if (!_contentRoots.Contains(effectiveRoot, StringComparer.OrdinalIgnoreCase))
        {
            _contentRoots.Insert(0, effectiveRoot);
        }

        _rootWorkshopIds[effectiveRoot] = workshopId;
        _workshopRoots[workshopId] = effectiveRoot;
        DiscoverCharacters();
        return true;
    }

    public ulong GetCharacterWorkshopId(string characterId) =>
        GetCharacterWorkshopId(characterId, _activeModFilter);

    public ulong GetCharacterWorkshopId(string characterId, ModFilterMode filter)
    {
        if (string.IsNullOrWhiteSpace(characterId) || filter == ModFilterMode.VanillaOnly)
            return 0UL;

        return _characterWorkshopIds.TryGetValue(characterId, out ulong wid) ? wid : 0UL;
    }

    public ulong GetWorkshopIdForScriptPath(string scriptPath)
    {
        if (string.IsNullOrWhiteSpace(scriptPath)) return 0UL;

        string fullScript = Path.GetFullPath(scriptPath);
        foreach (var kvp in _rootWorkshopIds)
        {
            string fullRoot = Path.GetFullPath(kvp.Key).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                              + Path.DirectorySeparatorChar;
            if (fullScript.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                return kvp.Value;
        }
        return 0UL;
    }

    public bool TryGetWorkshopRoot(ulong workshopId, out string? rootPath)
    {
        return _workshopRoots.TryGetValue(workshopId, out rootPath);
    }

    public string? ResolveCharacterScriptForWorkshop(ulong workshopId, string? characterId = null)
    {
        if (workshopId == 0UL || !_workshopRoots.TryGetValue(workshopId, out string? root) || string.IsNullOrWhiteSpace(root))
            return null;

        string[][] scriptFolderSegments =
        {
            new[] { "Scripts", "characters" },
            new[] { "Scripts", "chars" },
            new[] { "Scripts", "lua" }
        };

        var checkedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string[] segments in scriptFolderSegments)
        {
            string? folder = ResolveCaseInsensitivePath(root, segments, expectDirectory: true);
            if (folder == null || !checkedFolders.Add(folder)) continue;

            string[] luaFiles = Directory.GetFiles(folder);
            Array.Sort(luaFiles, StringComparer.OrdinalIgnoreCase);

            foreach (string luaFile in luaFiles)
            {
                if (!luaFile.EndsWith(".lua", StringComparison.OrdinalIgnoreCase)) continue;
                string id = Path.GetFileNameWithoutExtension(luaFile);
                if (string.IsNullOrWhiteSpace(characterId) ||
                    string.Equals(id, characterId, StringComparison.OrdinalIgnoreCase))
                {
                    return luaFile;
                }
            }
        }

        return null;
    }

    public string[] GetFilteredFighters(ModFilterMode filter)
    {
        if (_filteredCacheVersion != CatalogVersion)
        {
            _filteredFightersCache.Clear();
            _filteredCacheVersion = CatalogVersion;
        }

        if (_filteredFightersCache.TryGetValue(filter, out string[]? cached))
            return cached;

        IEnumerable<string> keys = filter switch
        {
            ModFilterMode.VanillaOnly => _vanillaCharacterScripts.Keys,
            ModFilterMode.ModsOnly    => _modCharacterScripts.Keys,
            _                         => _characterScripts.Keys
        };

        string[] result = keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray();
        _filteredFightersCache[filter] = result;
        return result;
    }

    public bool IsVanillaCharacter(string characterId) =>
        !string.IsNullOrWhiteSpace(characterId) && _vanillaCharacterScripts.ContainsKey(characterId);

    public bool TryGetVanillaCharacterHash(string characterId, out string? hash) =>
        _vanillaCharacterHashes.TryGetValue(characterId, out hash);

    public string? ResolveVanillaCharacterScript(string characterId)
    {
        if (string.IsNullOrWhiteSpace(characterId)) return null;
        return _vanillaCharacterScripts.TryGetValue(characterId, out string? path) && File.Exists(path)
            ? path
            : null;
    }

    public string? ResolveCharacterScript(string characterId) =>
        ResolveCharacterScript(characterId, _activeModFilter);

    public string? ResolveCharacterScript(string characterId, ModFilterMode filter)
    {
        if (filter == ModFilterMode.VanillaOnly &&
            _vanillaCharacterScripts.TryGetValue(characterId, out string? vanillaPath) &&
            File.Exists(vanillaPath))
        {
            return vanillaPath;
        }

        if (filter == ModFilterMode.ModsOnly &&
            _modCharacterScripts.TryGetValue(characterId, out string? modPath) &&
            File.Exists(modPath))
        {
            return modPath;
        }

        if (_characterScripts.TryGetValue(characterId, out string? path) && File.Exists(path))
            return path;

        return null;
    }

    private static bool TryNormalizeSafeRelativePath(string[]? relativeSegments, out string[] normalizedParts)
    {
        normalizedParts = Array.Empty<string>();
        if (relativeSegments == null || relativeSegments.Length == 0)
            return false;

        var parts = new List<string>(relativeSegments.Length * 2);
        for (int i = 0; i < relativeSegments.Length; i++)
        {
            string seg = relativeSegments[i];
            if (string.IsNullOrWhiteSpace(seg))
                return false;

            if (Path.IsPathRooted(seg) ||
                Path.IsPathFullyQualified(seg) ||
                seg.Contains(':') ||
                seg.StartsWith('/') ||
                seg.StartsWith('\\'))
            {
                return false;
            }

            string[] split = seg.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (split.Length == 0)
                return false;

            for (int j = 0; j < split.Length; j++)
            {
                string part = split[j];
                if (part == "." || part.Contains("..", StringComparison.Ordinal) || part.Contains(':'))
                    return false;
                parts.Add(part);
            }
        }

        if (parts.Count == 0)
            return false;

        normalizedParts = parts.ToArray();
        return true;
    }

    private static string? ResolveCaseInsensitivePath(string root, string[] parts, bool expectDirectory)
    {
        if (string.IsNullOrWhiteSpace(root) || parts.Length == 0 || !Directory.Exists(root))
            return null;

        string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                          + Path.DirectorySeparatorChar;

        string direct = root;
        for (int i = 0; i < parts.Length; i++)
            direct = Path.Combine(direct, parts[i]);

        string fullDirect = Path.GetFullPath(direct);
        if (fullDirect.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            if (expectDirectory ? Directory.Exists(fullDirect) : File.Exists(fullDirect))
                return fullDirect;
        }

        string current = root;
        for (int i = 0; i < parts.Length; i++)
        {
            bool isLast = i == parts.Length - 1;
            bool needFile = isLast && !expectDirectory;
            string target = parts[i];

            string[] candidates = needFile ? Directory.GetFiles(current) : Directory.GetDirectories(current);
            Array.Sort(candidates, StringComparer.OrdinalIgnoreCase);

            string? matched = null;
            for (int c = 0; c < candidates.Length; c++)
            {
                if (string.Equals(Path.GetFileName(candidates[c]), target, StringComparison.OrdinalIgnoreCase))
                {
                    matched = candidates[c];
                    break;
                }
            }

            if (matched == null)
                return null;

            current = matched;
        }

        string fullResolved = Path.GetFullPath(current);
        return fullResolved.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) ? fullResolved : null;
    }

    private static void ExtractZipCrossPlatform(string zipPath, string extractDir)
    {
        string fullExtractDir = Path.GetFullPath(extractDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                + Path.DirectorySeparatorChar;

        using ZipArchive archive = ZipFile.OpenRead(zipPath);
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            string normalized = entry.FullName.Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(normalized))
                continue;

            bool isDir = normalized.EndsWith('/');
            string[] rawParts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (rawParts.Length == 0)
                continue;

            var safeParts = new List<string>(rawParts.Length);
            bool unsafePath = false;
            for (int i = 0; i < rawParts.Length; i++)
            {
                string part = rawParts[i];
                if (part == ".") continue;
                if (part == ".." || part.Contains(':'))
                {
                    unsafePath = true;
                    break;
                }
                safeParts.Add(part);
            }

            if (unsafePath || safeParts.Count == 0)
                continue;

            string destPath = extractDir;
            for (int i = 0; i < safeParts.Count; i++)
                destPath = Path.Combine(destPath, safeParts[i]);

            string fullDest = Path.GetFullPath(destPath);
            if (!fullDest.StartsWith(fullExtractDir, StringComparison.OrdinalIgnoreCase))
                continue;

            if (isDir)
            {
                Directory.CreateDirectory(fullDest);
                continue;
            }

            string? parentDir = Path.GetDirectoryName(fullDest);
            if (!string.IsNullOrEmpty(parentDir))
                Directory.CreateDirectory(parentDir);

            entry.ExtractToFile(fullDest, overwrite: true);
        }
    }

    /// <summary>
    /// Searches all active Mod roots and BaseDir for a relative file path (case-insensitive across Windows, Linux, and macOS).
    /// Rejects directory traversal ('..') and rooted/drive paths.
    /// </summary>
    public string? ResolveFile(params string[] relativeSegments)
    {
        if (!TryNormalizeSafeRelativePath(relativeSegments, out string[] parts))
            return null;

        foreach (string root in _contentRoots)
        {
            string? resolved = ResolveCaseInsensitivePath(root, parts, expectDirectory: false);
            if (resolved != null)
                return resolved;
        }
        return null;
    }

    /// <summary>
    /// Returns all matching directories across BaseDir and Mods for a relative path (e.g. Assets/Sounds/Brawler).
    /// Rejects directory traversal ('..') and rooted/drive paths.
    /// </summary>
    public List<string> ResolveDirectories(params string[] relativeSegments)
    {
        var dirs = new List<string>();
        if (!TryNormalizeSafeRelativePath(relativeSegments, out string[] parts))
            return dirs;

        foreach (string root in _contentRoots)
        {
            string? resolved = ResolveCaseInsensitivePath(root, parts, expectDirectory: true);
            if (resolved != null && !dirs.Contains(resolved, StringComparer.OrdinalIgnoreCase))
            {
                dirs.Add(resolved);
            }
        }
        return dirs;
    }

    public static string ComputeFileHash(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        byte[] hashBytes = SHA256.HashData(stream);
        return Convert.ToHexString(hashBytes);
    }

    public static string ComputeStringHash(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            content = string.Empty;
        }
        else
        {
            if (content[0] == '\uFEFF')
                content = content[1..];
            if (content.Contains('\r'))
                content = content.Replace("\r\n", "\n").Replace('\r', '\n');
        }

        byte[] bytes = Encoding.UTF8.GetBytes(content);
        byte[] hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes);
    }
}