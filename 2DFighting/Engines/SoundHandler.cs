using System;
using System.Collections.Generic;
using MoonSharp.Interpreter;

[MoonSharpUserData]
public class SoundHandler : IDisposable
{
    private static readonly string[] SoundTypeNames = Enum.GetNames<SoundType>();

    private readonly ModManager _modManager;
    private readonly List<Character_Sounds> _activeSoundBanks = new();
    private Character_Sounds? _sharedSoundBank;
    private readonly ProceduralSoundBank _proceduralBank = new();

    public AudioBusMixer Mixer { get; } = new();

    public float Volume
    {
        get => Mixer.MasterVolume;
        set => Mixer.MasterVolume = value;
    }

    public SoundHandler(GameData data)
    {
        _modManager = data.Services!.ModManager;
        Mixer.MasterVolume = Math.Clamp(data.AppConfig.Sound.Volume / 100f, 0f, 1f);
        LoadSharedSoundBanks();
        _proceduralBank.GenerateDefaults();
        ReloadCharacterBanks(data.Player1, data.Player2);
    }

    public int ProceduralSoundCount => _proceduralBank.LoadedCount;

    public static bool IsSoundValid(NativeSound sound) => ProceduralSoundBank.IsSoundValid(sound);

    public bool TryGetProceduralSound(string name, out NativeSound sound) => _proceduralBank.TryGet(name, out sound);

    private void LoadSharedSoundBanks()
    {
        _sharedSoundBank = Character_Sounds.CreateSharedBank(_modManager);
    }

    public void UpdateTick(float dt) => Mixer.UpdateTick(dt);

    public float GetBusEffectiveVolume(string busName) => Mixer.GetEffectiveVolume(busName);

    public void SetBusVolumeFromLua(string busName, float volume) =>
        Mixer.SetBusVolume(busName, volume);

    public void SetBusLowPassFromLua(string busName, float cutoffHz) =>
        Mixer.SetBusLowPass(busName, cutoffHz);

    public void TriggerDuckFromLua(float targetGain = 0.05f, int holdFrames = 10, float recoverySeconds = 0.6f)
    {
        if (PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation) return;
        Mixer.TriggerDuck(targetGain, holdFrames, recoverySeconds);
    }

    public void PlayFromLua(Player? player, DynValue soundOrConfig)
    {
        if (PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || soundOrConfig.IsNil())
            return;

        string soundName = "";
        string bus = "sfx_character";
        float pitch = 1.0f;
        float volumeMult = 1.0f;

        if (soundOrConfig.Type == DataType.String)
        {
            soundName = soundOrConfig.String;
        }
        else if (soundOrConfig.Type == DataType.Table)
        {
            Table tbl = soundOrConfig.Table;
            soundName = tbl.Get("sound").String ?? tbl.Get("name").String ?? "";
            bus = tbl.Get("bus").String ?? "sfx_character";
            pitch = (float)(tbl.Get("pitch").CastToNumber() ?? 1.0);
            volumeMult = (float)(tbl.Get("volume").CastToNumber() ?? 1.0);

            DynValue duckVal = tbl.Get("duck_world");
            if (!duckVal.IsNil())
            {
                float duckGain = (float)(duckVal.CastToNumber() ?? 0.05);
                int duckFrames = (int)(tbl.Get("duck_frames").CastToNumber() ?? 10);
                float duckRecov = (float)(tbl.Get("duck_recovery").CastToNumber() ?? 0.6);
                TriggerDuckFromLua(duckGain, duckFrames, duckRecov);
            }
        }

        if (string.IsNullOrEmpty(soundName))
        {
            DiagnosticsLogger.LogSilentIssueOnce(
                "lua_playsound_empty",
                "PlaySound called from Lua with an empty or missing sound name.",
                LogSeverity.Warning
            );
            return;
        }

        PlayEx(player, soundName, bus, pitch, volumeMult);
    }

    public void PlayEx(Player? player, string soundNameOrType, string busName = "sfx_character", float pitch = 1.0f, float volumeMult = 1.0f)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || Volume <= 0f)
            return;

        float finalVolume = Math.Clamp(GetBusEffectiveVolume(busName) * volumeMult, 0f, 1f);
        float finalPitch = Math.Clamp(pitch, 0.2f, 3.0f);

        // 1. Procedural sound bank
        if (_proceduralBank.TryGet(soundNameOrType, out NativeSound procSound))
        {
            DispatchRaylibSound(procSound, finalVolume, finalPitch);
            return;
        }

        // 2. General SoundType enum
        if (Enum.TryParse<SoundType>(soundNameOrType, ignoreCase: true, out var parsedType) &&
            parsedType != SoundType.Skill)
        {
            PlaySoundInternal(player, parsedType, finalVolume, finalPitch);
            return;
        }

        // 3. Skill sound bank (with automatic fallback inside)
        PlaySkillSoundInternal(player, soundNameOrType, finalVolume, finalPitch);
    }

    private static bool DispatchRaylibSound(NativeSound sound, float volume, float pitch)
    {
        if (!IsSoundValid(sound))
        {
            DiagnosticsLogger.LogSilentIssueOnce(
                "dispatch_invalid_sound",
                "Attempted to play an unloaded or invalid Raylib Sound (frameCount == 0). Blocked to prevent native crash.",
                LogSeverity.Error
            );
            return false;
        }

        NativeAudio.SetSoundVolume(sound, volume);
        NativeAudio.SetSoundPitch(sound, pitch);
        NativeAudio.PlaySound(sound);
        return true;
    }

    private void PlayFallbackSound(string ownerName, string soundKey, float volume, float pitch)
    {
        DiagnosticsLogger.LogSilentIssueOnce(
            "sound_missing_fallback",
            ownerName,
            soundKey,
            static (owner, key) => $"Sound '{owner}:{key}' not found in character or shared banks; using procedural fallback.",
            LogSeverity.Warning
        );

        if (_proceduralBank.TryGet("default", out NativeSound fallback))
        {
            DispatchRaylibSound(fallback, volume * 0.6f, pitch);
        }
    }

    public void PlaySound(SoundType soundType)
    {
        float vol = GetBusEffectiveVolume("sfx_world");
        PlaySoundInternal(null, soundType, vol, 1.0f);
    }

    public void PlaySound(Player? player, SoundType soundType)
    {
        string bus = (soundType == SoundType.Hurt || soundType == SoundType.Block || soundType == SoundType.Death)
            ? "sfx_world"
            : "sfx_character";
        float vol = GetBusEffectiveVolume(bus);
        PlaySoundInternal(player, soundType, vol, 1.0f);
    }

    public void PlaySkillSound(Player? player, string skillName)
    {
        float vol = GetBusEffectiveVolume("sfx_character");
        PlaySkillSoundByName(player?.CurrentCharacter?.Name, skillName, vol, 1.0f);
    }

    public void PlaySkillSound(Character? character, string skillName)
    {
        float vol = GetBusEffectiveVolume("sfx_character");
        PlaySkillSoundByName(character?.Name, skillName, vol, 1.0f);
    }

    private void PlaySoundInternal(Player? player, SoundType soundType, float volume, float pitch)
    {
        if (PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || volume <= 0f) return;

        if (player?.CurrentCharacter != null)
        {
            string targetName = player.CurrentCharacter.Name;
            for (int i = 0; i < _activeSoundBanks.Count; i++)
            {
                if (_activeSoundBanks[i].CharacterName == targetName &&
                    _activeSoundBanks[i].TryGetSound(soundType, out NativeSound sound) &&
                    DispatchRaylibSound(sound, volume, pitch))
                {
                    return;
                }
            }

            if (_sharedSoundBank != null &&
                _sharedSoundBank.TryGetSound(soundType, out NativeSound sharedSound) &&
                DispatchRaylibSound(sharedSound, volume, pitch))
            {
                return;
            }

            PlayFallbackSound(targetName, SoundTypeNames[(int)soundType], volume, pitch);
            return;
        }

        if (_sharedSoundBank != null &&
            _sharedSoundBank.TryGetSound(soundType, out NativeSound globalShared) &&
            DispatchRaylibSound(globalShared, volume, pitch))
        {
            return;
        }

        for (int i = 0; i < _activeSoundBanks.Count; i++)
        {
            if (_activeSoundBanks[i].TryGetSound(soundType, out NativeSound charSound) &&
                DispatchRaylibSound(charSound, volume, pitch))
            {
                return;
            }
        }

        PlayFallbackSound("Global", SoundTypeNames[(int)soundType], volume, pitch);
    }

    private void PlaySkillSoundInternal(Player? player, string skillName, float volume, float pitch) =>
        PlaySkillSoundByName(player?.CurrentCharacter?.Name, skillName, volume, pitch);

    private void PlaySkillSoundByName(string? characterName, string skillName, float volume, float pitch)
    {
        if (PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || volume <= 0f) return;

        string targetName = characterName ?? "Global";

        if (!string.IsNullOrEmpty(characterName))
        {
            for (int i = 0; i < _activeSoundBanks.Count; i++)
            {
                if (_activeSoundBanks[i].CharacterName == targetName &&
                    _activeSoundBanks[i].TryGetSound(SoundType.Skill, skillName, out NativeSound sound) &&
                    DispatchRaylibSound(sound, volume, pitch))
                {
                    return;
                }
            }
        }

        if (_sharedSoundBank != null &&
            _sharedSoundBank.TryGetSound(SoundType.Skill, skillName, out NativeSound sharedSkillSound) &&
            DispatchRaylibSound(sharedSkillSound, volume, pitch))
        {
            return;
        }

        PlayFallbackSound(targetName, skillName, volume, pitch);
    }

    public void ReloadCharacterBanks(Player? p1, Player? p2)
    {
        foreach (var bank in _activeSoundBanks)
        {
            bank.Dispose();
        }
        _activeSoundBanks.Clear();

        Character?[] teamChars =
        {
            p1?.PrimaryCharacter,
            p1?.PartnerCharacter,
            p2?.PrimaryCharacter,
            p2?.PartnerCharacter
        };

        var loadedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < teamChars.Length; i++)
        {
            Character? ch = teamChars[i];
            if (ch == null || !loadedNames.Add(ch.Name))
                continue;

            _activeSoundBanks.Add(new Character_Sounds(ch, _modManager));
        }
    }

    public void Dispose()
    {
        foreach (var bank in _activeSoundBanks)
        {
            bank.Dispose();
        }
        _activeSoundBanks.Clear();

        _sharedSoundBank?.Dispose();
        _sharedSoundBank = null;

        _proceduralBank.Dispose();
    }
}
