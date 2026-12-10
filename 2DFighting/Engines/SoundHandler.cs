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
    private readonly BakedSoundBank _sfxBank = new();
    private readonly Random _variationRng = new();

    private float NextSignedVariation() => (_variationRng.NextSingle() * 2f) - 1f;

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
        _sfxBank.LoadFromDisk(_modManager);
        ReloadCharacterBanks(data.Player1, data.Player2);
    }

    public int BakedSoundCount => _sfxBank.LoadedCount;

    public static bool IsSoundValid(NativeSound sound) => BakedSoundBank.IsSoundValid(sound);

    public bool TryGetBakedSound(string name, out NativeSound sound) => _sfxBank.TryGet(name, out sound);

    public int BakedVariantCountFor(string name) => _sfxBank.VariantCountFor(name);

    public bool IsBakedSoundPlaying(string name) => _sfxBank.IsAnyVariantPlaying(name);

    public void StopBakedSound(string name) => _sfxBank.StopAllVariants(name);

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
        float pitchJitter = 0.04f;
        float volumeJitter = 0.05f;

        if (soundOrConfig.Type == DataType.String)
        {
            soundName = soundOrConfig.String;
        }
        else if (soundOrConfig.Type == DataType.Table)
        {
            Table tbl = soundOrConfig.Table;
            soundName = tbl.Get("sound").String ?? tbl.Get("name").String ?? tbl.Get("synth").String ?? "";
            bus = tbl.Get("bus").String ?? "sfx_character";
            pitch = (float)(tbl.Get("pitch").CastToNumber() ?? 1.0);
            volumeMult = (float)(tbl.Get("volume").CastToNumber() ?? 1.0);
            pitchJitter = Math.Clamp((float)(tbl.Get("pitch_jitter").CastToNumber() ?? 0.04), 0f, 0.15f);
            volumeJitter = Math.Clamp((float)(tbl.Get("volume_jitter").CastToNumber() ?? 0.05), 0f, 0.20f);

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

        PlayEx(player, soundName, bus, pitch, volumeMult, pitchJitter, volumeJitter);
    }

    public void PlayEx(
        Player? player,
        string soundNameOrType,
        string busName = "sfx_character",
        float pitch = 1.0f,
        float volumeMult = 1.0f,
        float pitchJitter = 0f,
        float volumeJitter = 0f)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || Volume <= 0f)
            return;

        float variedVolMult = volumeJitter > 0f ? volumeMult * (1f + NextSignedVariation() * volumeJitter) : volumeMult;
        float variedPitch = pitchJitter > 0f ? pitch * (1f + NextSignedVariation() * pitchJitter) : pitch;

        float finalVolume = Math.Clamp(GetBusEffectiveVolume(busName) * variedVolMult, 0f, 1f);
        float finalPitch = Math.Clamp(variedPitch, 0.2f, 3.0f);

        // 1. Baked SFX bank
        if (_sfxBank.TryGetRandomVariant(soundNameOrType, _variationRng, out NativeSound procSound))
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
            static (owner, key) => $"Sound '{owner}:{key}' not found in character or shared banks; using default SFX fallback.",
            LogSeverity.Warning
        );

        if (_sfxBank.TryGetRandomVariant("default", _variationRng, out NativeSound fallback))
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
        string bus = (soundType == SoundType.Hurt || soundType == SoundType.Block || soundType == SoundType.Death || soundType == SoundType.BlockBreak)
            ? "sfx_world"
            : "sfx_character";
        float vol = GetBusEffectiveVolume(bus);
        PlaySoundInternal(player, soundType, vol, 1.0f);
    }

    public void PlayHitSound(Player? defender, bool isHeavy)
    {
        PlayHitSound(defender, isHeavy ? CombatResolver.HeavyHitstopDamageThreshold : 16);
    }

    public void PlayHitSound(Player? defender, int damage)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation)
            return;

        float vol = GetBusEffectiveVolume("sfx_world");
        if (vol <= 0f) return;

        if (TryPlayWavForSoundType(defender, SoundType.Hurt, vol, 1.0f))
            return;

        string procKey;
        float pitchJitter;
        if (damage < 13)
        {
            procKey = "combat_hurt_light";
            pitchJitter = 0.06f;
        }
        else if (damage < 22)
        {
            procKey = "combat_hurt";
            pitchJitter = 0.05f;
        }
        else
        {
            procKey = "combat_hurt_heavy";
            pitchJitter = 0.035f;
        }

        if (_sfxBank.TryGetRandomVariant(procKey, _variationRng, out NativeSound hitSound))
        {
            float variedVol = Math.Clamp(vol * (1f + NextSignedVariation() * 0.05f), 0f, 1f);
            float variedPitch = Math.Clamp(1.0f + NextSignedVariation() * pitchJitter, 0.2f, 3.0f);
            DispatchRaylibSound(hitSound, variedVol, variedPitch);
        }
    }

    public void PlaySkillSound(Player? player, string skillName, bool allowFallback = true)
    {
        float vol = GetBusEffectiveVolume("sfx_character");
        PlaySkillSoundByName(player?.CurrentCharacter?.Name, skillName, vol, 1.0f, allowFallback);
    }

    public void PlaySkillSound(Character? character, string skillName, bool allowFallback = true)
    {
        float vol = GetBusEffectiveVolume("sfx_character");
        PlaySkillSoundByName(character?.Name, skillName, vol, 1.0f, allowFallback);
    }

    private static bool TryGetProceduralFallbackForSoundType(SoundType soundType, out string procKey)
    {
        switch (soundType)
        {
            case SoundType.Hurt:
                procKey = "combat_hurt";
                return true;
            case SoundType.Block:
                procKey = "combat_block";
                return true;
            case SoundType.BlockBreak:
                procKey = "combat_block_break";
                return true;
            case SoundType.OnCounter:
                procKey = "combat_counter";
                return true;
            case SoundType.Death:
                procKey = "combat_ko";
                return true;
            case SoundType.RoundStart:
                procKey = "prism_chime";
                return true;
            case SoundType.CustomOnHit:
            default:
                procKey = string.Empty;
                return false;
        }
    }

    private bool TryPlayWavForSoundType(Player? player, SoundType soundType, float volume, float pitch)
    {
        if (player?.CurrentCharacter != null)
        {
            string targetName = player.CurrentCharacter.Name;
            for (int i = 0; i < _activeSoundBanks.Count; i++)
            {
                if (_activeSoundBanks[i].CharacterName == targetName &&
                    _activeSoundBanks[i].TryGetSound(soundType, out NativeSound sound) &&
                    DispatchRaylibSound(sound, volume, pitch))
                {
                    return true;
                }
            }

            if (_sharedSoundBank != null &&
                _sharedSoundBank.TryGetSound(soundType, out NativeSound sharedSound) &&
                DispatchRaylibSound(sharedSound, volume, pitch))
            {
                return true;
            }

            return false;
        }

        if (_sharedSoundBank != null &&
            _sharedSoundBank.TryGetSound(soundType, out NativeSound globalShared) &&
            DispatchRaylibSound(globalShared, volume, pitch))
        {
            return true;
        }

        for (int i = 0; i < _activeSoundBanks.Count; i++)
        {
            if (_activeSoundBanks[i].TryGetSound(soundType, out NativeSound charSound) &&
                DispatchRaylibSound(charSound, volume, pitch))
            {
                return true;
            }
        }

        return false;
    }

    private void PlaySoundInternal(Player? player, SoundType soundType, float volume, float pitch)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || volume <= 0f)
            return;

        if (TryPlayWavForSoundType(player, soundType, volume, pitch))
            return;

        if (TryGetProceduralFallbackForSoundType(soundType, out string procKey) &&
            _sfxBank.TryGetRandomVariant(procKey, _variationRng, out NativeSound procSound))
        {
            float finalVol = volume;
            float finalPitch = pitch;
            if (soundType == SoundType.Block || soundType == SoundType.Hurt)
            {
                finalVol = Math.Clamp(volume * (1f + NextSignedVariation() * 0.05f), 0f, 1f);
                finalPitch = Math.Clamp(pitch * (1f + NextSignedVariation() * 0.045f), 0.2f, 3.0f);
            }
            DispatchRaylibSound(procSound, finalVol, finalPitch);
            return;
        }

        if (soundType == SoundType.CustomOnHit)
            return;

        string targetName = player?.CurrentCharacter?.Name ?? "Global";
        PlayFallbackSound(targetName, SoundTypeNames[(int)soundType], volume, pitch);
    }

    private void PlaySkillSoundInternal(Player? player, string skillName, float volume, float pitch) =>
        PlaySkillSoundByName(player?.CurrentCharacter?.Name, skillName, volume, pitch, allowFallback: true);

    private void PlaySkillSoundByName(string? characterName, string skillName, float volume, float pitch, bool allowFallback = true)
    {
        if (PhysicsEngine.IsHeadlessThread || PhysicsEngine.IsTrainingMode || PhysicsEngine.SuppressPresentation || volume <= 0f)
            return;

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

        if (!allowFallback)
            return;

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

        _sfxBank.Dispose();
    }
}
