using System;
using System.Collections.Generic;
using System.IO;
using Raylib_cs;

public enum SoundType
{
    Hurt,
    Block,
    BlockBreak,
    Skill,
    OnCounter,
    Death,
    RoundStart,
    CustomOnHit,
}

public class Character_Sounds : IDisposable
{
    public const string SHARED_BANK_NAME = "__SHARED__";
    private static readonly string[] SoundTypeNames = Enum.GetNames<SoundType>();

    private readonly ModManager _modManager;
    private readonly DeterministicRng _soundRng = new(DeterministicRng.DefaultSeed);

    public string CharacterName { get; }
    public bool IsSharedBank => CharacterName == SHARED_BANK_NAME;
    public Dictionary<SoundType, List<NativeSound>> Sounds { get; } = new();
    public Dictionary<string, List<NativeSound>> SkillSounds { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Character_Sounds(Character character, ModManager modManager)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(modManager);
        _modManager = modManager;
        CharacterName = character.Name;
        LoadSoundsForCharacter(character);
    }

    private Character_Sounds(ModManager modManager)
    {
        ArgumentNullException.ThrowIfNull(modManager);
        _modManager = modManager;
        CharacterName = SHARED_BANK_NAME;
        LoadSharedSounds();
    }

    public static Character_Sounds CreateSharedBank(ModManager modManager) => new Character_Sounds(modManager);

    private string? GetCharacterFolder()
    {
        string[][] candidateSegments =
        {
            new[] { "Assets", "Sounds", CharacterName },
            new[] { "Assets", "Sounds", CharacterName.ToLowerInvariant() },
            new[] { "Characters", "assets", CharacterName.ToLowerInvariant(), "sounds" }
        };

        foreach (string[] segments in candidateSegments)
        {
            var matches = _modManager.ResolveDirectories(segments);
            if (matches.Count > 0)
                return matches[0];
        }

        DiagnosticsLogger.LogSilentIssueOnce(
            $"sound_folder_missing_{CharacterName}",
            $"No dedicated sound folder found for '{CharacterName}'. Will use SharedSoundBank fallbacks. (Checked: Assets/Sounds/{CharacterName} in Base & Mods)",
            LogSeverity.Info
        );
        return null;
    }

    private string? GetSharedFolder()
    {
        string[][] candidateSegments =
        {
            new[] { "Assets", "Sounds", "Shared" },
            new[] { "Assets", "Sounds", "Default" },
            new[] { "Assets", "Sounds" },
            new[] { "Characters", "assets", "shared", "sounds" }
        };

        foreach (string[] segments in candidateSegments)
        {
            var matches = _modManager.ResolveDirectories(segments);
            if (matches.Count > 0)
                return matches[0];
        }

        DiagnosticsLogger.LogSilentIssueOnce(
            "sound_folder_missing_shared",
            "Shared sound folder not found. Create 'Assets/Sounds/Shared/' to provide global fallback audio.",
            LogSeverity.Warning
        );
        return null;
    }

    private void LoadSharedSounds()
    {
        string? sharedFolder = GetSharedFolder();
        if (sharedFolder == null) return;

        LoadGeneralSoundTypesFromFolder(sharedFolder);
        AddSkillSoundFiles(sharedFolder, "default", "Skill.wav", "Skill_default*.wav");
    }

    private void LoadSoundsForCharacter(Character character)
    {
        string? charFolder = GetCharacterFolder();
        if (charFolder == null) return;

        LoadGeneralSoundTypesFromFolder(charFolder);
        AddSkillSoundFiles(charFolder, "default", "Skill.wav", "Skill_default*.wav");

        foreach (string skillName in character.Skills.Keys)
        {
            AddSkillSoundFiles(
                charFolder,
                skillName,
                $"Skill_{skillName}.wav",
                $"Skill_{skillName}_*.wav",
                $"{skillName}.wav",
                $"{skillName}_*.wav"
            );
        }
    }

    private static void TryAddLoadedSound(string filePath, List<NativeSound> target)
    {
        NativeSound loaded = NativeAudio.LoadSound(filePath);
        if (NativeAudio.IsSoundValid(loaded))
        {
            target.Add(loaded);
        }
    }

    private void LoadGeneralSoundTypesFromFolder(string folder)
    {
        if (!Raylib.IsAudioDeviceReady() || !Directory.Exists(folder)) return;

        string[] allFiles = Directory.GetFiles(folder);
        Array.Sort(allFiles, StringComparer.OrdinalIgnoreCase);

        foreach (SoundType type in Enum.GetValues<SoundType>())
        {
            if (type == SoundType.Skill) continue;

            var soundList = new List<NativeSound>();
            string exactName = $"{type}.wav";
            string prefixName = $"{type}_";

            for (int i = 0; i < allFiles.Length; i++)
            {
                string file = allFiles[i];
                string fileName = Path.GetFileName(file);
                bool matchesExact = string.Equals(fileName, exactName, StringComparison.OrdinalIgnoreCase);
                bool matchesPrefix = fileName.StartsWith(prefixName, StringComparison.OrdinalIgnoreCase) &&
                                     fileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase);
                if (matchesExact || matchesPrefix)
                {
                    TryAddLoadedSound(file, soundList);
                }
            }

            if (soundList.Count > 0)
            {
                Sounds[type] = soundList;
            }
        }
    }

    private void AddSkillSoundFiles(string folder, string key, params string[] patterns)
    {
        if (!Raylib.IsAudioDeviceReady() || !Directory.Exists(folder)) return;

        string[] allFiles = Directory.GetFiles(folder);
        Array.Sort(allFiles, StringComparer.OrdinalIgnoreCase);

        var list = SkillSounds.TryGetValue(key, out var existing) ? existing : new List<NativeSound>();

        foreach (string pattern in patterns)
        {
            int starIdx = pattern.IndexOf('*');
            if (starIdx >= 0)
            {
                string prefix = pattern[..starIdx];
                string suffix = pattern[(starIdx + 1)..];
                for (int i = 0; i < allFiles.Length; i++)
                {
                    string file = allFiles[i];
                    string fileName = Path.GetFileName(file);
                    if (fileName.Length >= prefix.Length + suffix.Length &&
                        fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                        fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    {
                        TryAddLoadedSound(file, list);
                    }
                }
            }
            else
            {
                for (int i = 0; i < allFiles.Length; i++)
                {
                    string file = allFiles[i];
                    if (string.Equals(Path.GetFileName(file), pattern, StringComparison.OrdinalIgnoreCase))
                    {
                        TryAddLoadedSound(file, list);
                        break;
                    }
                }
            }
        }

        if (list.Count > 0)
        {
            SkillSounds[key] = list;
        }
    }

    public bool TryGetSound(SoundType type, out NativeSound sound)
    {
        if (type == SoundType.Skill)
        {
            DiagnosticsLogger.LogSilentIssueOnce(
                "sound_noskill",
                CharacterName,
                SoundTypeNames[(int)type],
                static (charName, soundType) => $"PlaySound(SoundType.{soundType}) called on '{charName}' without a skillName; falling back to 'default' skill sound.",
                LogSeverity.Info
            );
            return TryGetSound(SoundType.Skill, "default", out sound);
        }

        if (Sounds.TryGetValue(type, out var list) && list.Count > 0)
        {
            sound = list.Count == 1 ? list[0] : list[_soundRng.NextInt(list.Count)];
            return true;
        }

        sound = default;
        return false;
    }

    public bool TryGetSound(SoundType type, string skillName, out NativeSound sound)
    {
        if (type == SoundType.Skill)
        {
            if (!string.IsNullOrEmpty(skillName) &&
                SkillSounds.TryGetValue(skillName, out var skillList) &&
                skillList.Count > 0)
            {
                sound = skillList.Count == 1 ? skillList[0] : skillList[_soundRng.NextInt(skillList.Count)];
                return true;
            }

            if (SkillSounds.TryGetValue("default", out var defaultList) && defaultList.Count > 0)
            {
                if (!IsSharedBank && !string.Equals(skillName, "default", StringComparison.OrdinalIgnoreCase))
                {
                    DiagnosticsLogger.LogSilentIssueOnce(
                        "sound_skill_default",
                        CharacterName,
                        skillName,
                        static (charName, skill) => $"Character '{charName}' has no custom audio for skill '{skill}'; using character default Skill.wav.",
                        LogSeverity.Info
                    );
                }
                sound = defaultList.Count == 1 ? defaultList[0] : defaultList[PhysicsEngine.NextRandomInt(defaultList.Count)];
                return true;
            }

            sound = default;
            return false;
        }

        DiagnosticsLogger.LogSilentIssueOnce(
            "sound_wrong_overload",
            CharacterName,
            SoundTypeNames[(int)type],
            static (charName, soundType) => $"TryGetSound(SoundType.{soundType}) called for non-skill SoundType on '{charName}'. Routing to standard TryGetSound.",
            LogSeverity.Warning
        );
        return TryGetSound(type, out sound);
    }

    public void Dispose()
    {
        foreach (var soundList in Sounds.Values)
        {
            foreach (var s in soundList)
            {
                if (NativeAudio.IsSoundValid(s))
                {
                    NativeAudio.UnloadSound(s);
                }
            }
        }
        Sounds.Clear();

        foreach (var skillList in SkillSounds.Values)
        {
            foreach (var s in skillList)
            {
                if (NativeAudio.IsSoundValid(s))
                {
                    NativeAudio.UnloadSound(s);
                }
            }
        }
        SkillSounds.Clear();
    }
}