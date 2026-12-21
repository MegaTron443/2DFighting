using System;
using System.Collections.Generic;
using System.IO;

namespace RaylibGui;

/// <summary>
/// Abstraction allowing host apps (mods, VFS, asset packs) to resolve UI fonts, textures, and shaders.
/// </summary>
public interface IGuiAssetResolver
{
    /// <summary>Resolves a relative asset path to an existing file path, or null if not found.</summary>
    string? ResolveFile(params string[] relativeSegments);
    /// <summary>Resolves a relative directory path to all matching directories.</summary>
    IReadOnlyList<string> ResolveDirectories(params string[] relativeSegments);
}

/// <summary>
/// Default standalone resolver searching relative to the app base directory and current working directory.
/// </summary>
public sealed class FileSystemGuiAssetResolver : IGuiAssetResolver
{
    private readonly string[] _roots;

    /// <summary>Creates a filesystem resolver searching optional extra roots, base directory, and working directory.</summary>
    public FileSystemGuiAssetResolver(params string[] additionalRoots)
    {
        var list = new List<string>();
        if (additionalRoots != null)
        {
            for (int i = 0; i < additionalRoots.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(additionalRoots[i]))
                    list.Add(additionalRoots[i]);
            }
        }

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        if (!string.IsNullOrWhiteSpace(baseDir))
            list.Add(baseDir);

        string cwd = Environment.CurrentDirectory;
        if (!string.IsNullOrWhiteSpace(cwd) && !string.Equals(cwd, baseDir, StringComparison.OrdinalIgnoreCase))
            list.Add(cwd);

        _roots = list.ToArray();
    }

    /// <summary>Resolves a relative path against configured roots, returning null if missing or unsafe.</summary>
    public string? ResolveFile(params string[] relativeSegments)
    {
        if (relativeSegments == null || relativeSegments.Length == 0)
            return null;

        string combined = Path.Combine(relativeSegments);
        if (Path.IsPathRooted(combined))
            return File.Exists(combined) ? combined : null;

        if (combined.Contains("..", StringComparison.Ordinal))
            return null;

        for (int i = 0; i < _roots.Length; i++)
        {
            string candidate = Path.Combine(_roots[i], combined);
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    /// <summary>Returns all existing directories matching the given relative path segments.</summary>
    public IReadOnlyList<string> ResolveDirectories(params string[] relativeSegments)
    {
        var results = new List<string>();
        if (relativeSegments == null || relativeSegments.Length == 0)
            return results;

        string combined = Path.Combine(relativeSegments);
        if (Path.IsPathRooted(combined))
        {
            if (Directory.Exists(combined))
                results.Add(combined);
            return results;
        }

        if (combined.Contains("..", StringComparison.Ordinal))
            return results;

        for (int i = 0; i < _roots.Length; i++)
        {
            string candidate = Path.Combine(_roots[i], combined);
            if (Directory.Exists(candidate) && !results.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                results.Add(candidate);
        }

        return results;
    }
}
