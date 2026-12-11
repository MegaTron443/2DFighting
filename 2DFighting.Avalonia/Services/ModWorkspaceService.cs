using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.Services;

public sealed record ModSaveResult(
    string ModDirectory,
    string LuaPath,
    string AxmlPath,
    string CanonicalHash);

public sealed class ModWorkspaceService
{
    private readonly CharacterIrTranslator _translator = new();

    public string ModsRoot { get; set; }
    public string GameContentRoot { get; set; }

    public ModWorkspaceService(string? modsRoot = null, string? gameContentRoot = null)
    {
        GameContentRoot = gameContentRoot ?? ResolveDefaultGameRoot();
        ModsRoot = modsRoot ?? Path.Combine(GameContentRoot, "Mods");
    }

    public static string ResolveDefaultGameRoot() =>
        ResolveGameRootFrom(AppDomain.CurrentDomain.BaseDirectory);

    public static string ResolveGameRootFrom(string startDirectory)
    {
        if (string.IsNullOrWhiteSpace(startDirectory))
            return AppDomain.CurrentDomain.BaseDirectory;

        string fullStart = Path.GetFullPath(startDirectory);
        if (IsGameContentRoot(fullStart))
            return fullStart;

        DirectoryInfo? dir = new DirectoryInfo(fullStart);
        for (int i = 0; i < 6 && dir != null; i++)
        {
            string[] candidates =
            {
                Path.Combine(dir.FullName, "Game"),
                Path.Combine(dir.FullName, "2DFighting"),
                dir.FullName
            };
            foreach (string candidate in candidates)
            {
                if (IsGameContentRoot(candidate))
                    return candidate;
            }
            dir = dir.Parent;
        }

        return fullStart;
    }

    private static bool IsGameContentRoot(string path) =>
        Directory.Exists(Path.Combine(path, "Assets")) &&
        Directory.Exists(Path.Combine(path, "Scripts"));

    public static string SanitizeSegment(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        string cleaned = new string(value.Trim().Select(c =>
            (char.IsLetterOrDigit(c) || c == '_' || c == '-') ? c : '_').ToArray());
        cleaned = cleaned.Trim('_');
        if (string.IsNullOrEmpty(cleaned) || cleaned.Contains("..", StringComparison.Ordinal))
            return fallback;
        return cleaned;
    }

    public ModSaveResult SaveMod(string modName, string fighterId, CharacterIr ir)
    {
        ArgumentNullException.ThrowIfNull(ir);

        string safeMod = SanitizeSegment(modName, "MyMod");
        string safeFighter = SanitizeSegment(fighterId, "custom_fighter").ToLowerInvariant();

        string modDir = Path.Combine(ModsRoot, safeMod);
        string scriptsDir = Path.Combine(modDir, "Scripts", "characters");
        string assetsDir = Path.Combine(modDir, "Assets", "Characters", safeFighter);

        Directory.CreateDirectory(ModsRoot);
        Directory.CreateDirectory(modDir);
        Directory.CreateDirectory(scriptsDir);
        Directory.CreateDirectory(assetsDir);

        string lua = _translator.IrToLua(ir);
        string axml = _translator.IrToAvaloniaXml(ir);
        string hash = _translator.ComputeCanonicalHash(ir);

        string luaPath = Path.Combine(scriptsDir, $"{safeFighter}.lua");
        string axmlPath = Path.Combine(scriptsDir, $"{safeFighter}.axml");

        File.WriteAllText(luaPath, lua);
        File.WriteAllText(axmlPath, axml);

        return new ModSaveResult(modDir, luaPath, axmlPath, hash);
    }

    public string ExportModZip(string modName)
    {
        string safeMod = SanitizeSegment(modName, "MyMod");
        string modDir = Path.Combine(ModsRoot, safeMod);
        if (!Directory.Exists(modDir))
            Directory.CreateDirectory(modDir);

        string zipPath = Path.Combine(ModsRoot, $"{safeMod}.zip");
        if (File.Exists(zipPath))
            File.Delete(zipPath);

        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (string file in Directory.GetFiles(modDir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(modDir, file).Replace('\\', '/');
            archive.CreateEntryFromFile(file, rel, CompressionLevel.Optimal);
        }

        return zipPath;
    }

    public IReadOnlyList<string> ListVanillaFighterFiles()
    {
        string charDir = Path.Combine(GameContentRoot, "Scripts", "characters");
        if (!Directory.Exists(charDir))
            return Array.Empty<string>();

        string[] files = Directory.GetFiles(charDir, "*.lua");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        return files;
    }

    public IReadOnlyList<string> ListSavedModFolders()
    {
        if (!Directory.Exists(ModsRoot))
            return Array.Empty<string>();

        return Directory.GetDirectories(ModsRoot)
            .Select(Path.GetFileName)
            .Where(n => !string.IsNullOrEmpty(n))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray()!;
    }

    public string? ResolveAssetPath(string? relativePath, string? currentModName)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;

        string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (!string.IsNullOrWhiteSpace(currentModName))
        {
            string modCandidate = Path.Combine(ModsRoot, SanitizeSegment(currentModName, "MyMod"), normalized);
            if (File.Exists(modCandidate))
                return modCandidate;
        }

        string gameCandidate = Path.Combine(GameContentRoot, normalized);
        if (File.Exists(gameCandidate))
            return gameCandidate;

        return null;
    }

    public CharacterIr LoadFromFile(string filePath)
    {
        string text = File.ReadAllText(filePath);
        return filePath.EndsWith(".axml", StringComparison.OrdinalIgnoreCase) ||
               filePath.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
            ? _translator.AvaloniaXmlToIr(text)
            : _translator.LuaToIr(text);
    }

    public static CharacterIr CreateStarterCharacter(string name = "NewFighter")
    {
        var ir = new CharacterIr
        {
            Name = name,
            Description = "Custom fighter created with 2DFighting Character Studio.",
            Constants = new Dictionary<string, double>(StringComparer.Ordinal)
            {
                ["LUNGE_SPEED"] = 240.0
            },
            SfxBank = new Dictionary<string, SfxDef>(StringComparer.Ordinal)
            {
                ["slash_hit"] = new SfxDef { Sound = "blade_thrust", Pitch = 1.0, Volume = 0.85, PitchJitter = 0.04, VolumeJitter = 0.05 }
            },
            Physics = new PhysicsIr
            {
                WidthPct = 0.05,
                HeightPct = 0.20,
                WalkSpeedPct = 0.26,
                JumpForcePct = -0.66,
                GravityPct = 1.40,
                Friction = 0.85
            },
            Rendering = new RenderingIr
            {
                FrameWidth = 128,
                FrameHeight = 128,
                BodyColor = new RgbColorIr(90, 175, 255),
                Parts = new Dictionary<string, PartIr>(StringComparer.Ordinal)
                {
                    ["body"] = new PartIr { Name = "body", ZOrder = 2, OffsetXPct = 0.0, OffsetYPct = 0.02, WidthPct = 0.65, HeightPct = 0.45, Color = new RgbColorIr(80, 165, 250) },
                    ["head"] = new PartIr { Name = "head", ZOrder = 3, OffsetXPct = 0.02, OffsetYPct = -0.27, WidthPct = 0.36, HeightPct = 0.22, Color = new RgbColorIr(220, 235, 255) },
                    ["weapon"] = new PartIr { Name = "weapon", ZOrder = 4, IsSocket = true, OffsetXPct = 0.36, OffsetYPct = -0.02, WidthPct = 0.55, HeightPct = 0.14, RotationDeg = -18, Color = new RgbColorIr(255, 190, 80) }
                }
            },
            Animations = new Dictionary<string, AnimationClipIr>(StringComparer.Ordinal)
            {
                ["idle"] = new AnimationClipIr { Name = "idle", StartFrame = 0, FrameCount = 1, Speed = 6 },
                ["quick_slash"] = new AnimationClipIr
                {
                    Name = "quick_slash",
                    Keyframes = new List<KeyframeIr>
                    {
                        new() { AtlasFrame = 0, HoldTicks = 4, SpawnAfterimage = false, WeaponOffsetX = -0.15, WeaponOffsetY = -0.12, WeaponAngleDeg = -55 },
                        new() { AtlasFrame = 0, HoldTicks = 4, SpawnAfterimage = true,  WeaponOffsetX =  0.48, WeaponOffsetY =  0.00, WeaponAngleDeg =  12 },
                        new() { AtlasFrame = 0, HoldTicks = 6, SpawnAfterimage = false, WeaponOffsetX =  0.25, WeaponOffsetY =  0.02, WeaponAngleDeg = -10 }
                    }
                }
            },
            Skills = new Dictionary<string, SkillIr>(StringComparer.Ordinal)
            {
                ["quick_slash"] = new SkillIr
                {
                    Name = "quick_slash",
                    InputTrigger = "Keys.KeyRight",
                    Animation = "quick_slash",
                    Damage = 12,
                    AttackHeight = "mid",
                    StartupFrames = 4,
                    ActiveFrames = 4,
                    RecoveryFrames = 6,
                    Hitbox = new HitboxIr { XOffsetPct = 0.65, YOffsetPct = 0.15, WidthPct = 1.10, HeightPct = 0.40 },
                    HitStun = 0.28,
                    CooldownTime = 0.45,
                    IsCustomLogic = true,
                    OnCustomLogic = new List<ActionBlock>
                    {
                        new OnFrameRangeBlock
                        {
                            StartFrame = 0,
                            EndFrame = 4,
                            Body = new List<ActionBlock>
                            {
                                new LerpPartWindowBlock
                                {
                                    Target = "character",
                                    PartName = "weapon",
                                    X0 = "0.20",
                                    Y0 = "-0.12",
                                    R0 = "-55",
                                    X1 = "0.52",
                                    Y1 = "0.0",
                                    R1 = "18",
                                    TExpr = "f / 4.0"
                                }
                            }
                        },
                        new OnFrameEqualsBlock
                        {
                            Frame = 4,
                            Body = new List<ActionBlock>
                            {
                                new SetVelocityBlock { Target = "player", Vx = "LUNGE_SPEED", Vy = "0" },
                                new PlaySkillSfxBlock { Owner = "player", SfxKey = "slash_hit" }
                            }
                        }
                    },
                    OnHit = new List<ActionBlock>
                    {
                        new ApplyHitForceBlock { Attacker = "player", Defender = "target", Damage = "12", HitStun = "0.28", KnockbackPct = "0.14" },
                        new SetHitstopBlock { Frames = "3" }
                    }
                }
            }
        };

        BlockIdAssigner.EnsureDeterministicIds(ir);
        return ir;
    }
}
