using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using MoonSharp.Interpreter;
using Raylib_cs;

public static class SoundBankTests
{
    public static int RunAll()
    {
        var deviceFreeTests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("NativeSoundStructLayout_MatchesRaylibNativeABI", Test1_NativeSoundStructLayout),
            ("BakedSfxDirectory_ContainsValidMono16Bit44100Wavs", Test2_BakedSfxWavHeadersAndFormat),
            ("BakedSoundBank_WithoutAudioDevice_HandlesGracefully", Test3_WithoutAudioDevice),
            ("AllBakedSfxWavs_ProduceValidNonSilentPcm", Test7_AllBakedSfxWavsValidPcm),
            ("AllCharacterLuaScripts_ReferenceValidBakedSounds", Test9_AllCharacterLuaScriptsValid),
            ("CombatPresetsNotHighPitched_WeightedZeroCrossingsBelowThreshold", Test10_CombatPresetsNotHighPitched),
        };

        var audioDeviceTests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("BakedSoundBank_LoadFromDisk_LoadsAllSoundsAndPlaysCleanly", Test4_BakedSoundBankLoadsAllAndPlaysCleanly),
            ("SoundHandler_DispatchesBakedLuaTableAndFallbackSounds", Test5_SoundHandlerDispatchAndDucking),
            ("CharacterSounds_SharedBankWavLoad_ProducesValidNativeSound", Test6_SharedBankWavLoad),
            ("SoundHandler_RoutesCombatSoundTypesAndCustomSkillFallback", Test8_CombatSoundTypesAndFallback),
        };

        int failed = 0;
        int total = deviceFreeTests.Length + audioDeviceTests.Length;

        static void RunGroup((string Name, Func<(bool Passed, string Details)> Run)[] group, ref int failCount)
        {
            foreach (var (name, run) in group)
            {
                try
                {
                    var (passed, details) = run();
                    if (passed)
                    {
                        Console.WriteLine($"[PASS] {name}: {details}");
                    }
                    else
                    {
                        failCount++;
                        Console.WriteLine($"[FAIL] {name}: {details}");
                    }
                }
                catch (Exception ex)
                {
                    failCount++;
                    Console.WriteLine($"[FAIL] {name}: Exception: {ex}");
                }
            }
        }

        RunGroup(deviceFreeTests, ref failed);

        bool initializedHere = false;
        if (!Raylib.IsAudioDeviceReady())
        {
            Raylib.InitAudioDevice();
            initializedHere = true;
        }

        try
        {
            RunGroup(audioDeviceTests, ref failed);
        }
        finally
        {
            if (initializedHere && Raylib.IsAudioDeviceReady())
            {
                Raylib.CloseAudioDevice();
            }
        }

        Console.WriteLine($"\nSummary: {total - failed}/{total} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    private static void FailIf(List<string> errors, bool condition, string message)
    {
        if (condition) errors.Add(message);
    }

    private static string GetBakedSfxDir() =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds", "SFX");

    private static Dictionary<string, List<string>> DiscoverBakedKeys(string sfxDir)
    {
        var grouped = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(sfxDir))
            return grouped;

        string[] wavs = Directory.GetFiles(sfxDir, "*.wav", SearchOption.TopDirectoryOnly);
        Array.Sort(wavs, StringComparer.OrdinalIgnoreCase);
        foreach (string wav in wavs)
        {
            string stem = Path.GetFileNameWithoutExtension(wav);
            string baseKey = BakedSoundBank.GetBaseKeyFromFileName(stem);
            if (!grouped.TryGetValue(baseKey, out var list))
            {
                list = new List<string>();
                grouped[baseKey] = list;
            }
            list.Add(wav);
        }
        return grouped;
    }

    private static bool TryReadMono16BitPcmWav(string path, out int sampleRate, out short[] pcm, out string error)
    {
        sampleRate = 0;
        pcm = Array.Empty<short>();
        error = string.Empty;

        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var br = new BinaryReader(fs);

        if (fs.Length < 44)
        {
            error = $"File too small ({fs.Length} bytes).";
            return false;
        }

        string riff = Encoding.ASCII.GetString(br.ReadBytes(4));
        br.ReadInt32(); // riff size
        string wave = Encoding.ASCII.GetString(br.ReadBytes(4));
        if (riff != "RIFF" || wave != "WAVE")
        {
            error = $"Invalid RIFF/WAVE header ({riff}/{wave}).";
            return false;
        }

        bool foundFmt = false;
        bool foundData = false;
        short audioFormat = 0;
        short channels = 0;
        short bitsPerSample = 0;

        while (fs.Position + 8 <= fs.Length)
        {
            string chunkId = Encoding.ASCII.GetString(br.ReadBytes(4));
            int chunkSize = br.ReadInt32();
            if (chunkSize < 0 || fs.Position + chunkSize > fs.Length)
            {
                error = $"Invalid chunk '{chunkId}' size={chunkSize}.";
                return false;
            }

            if (chunkId == "fmt ")
            {
                if (chunkSize < 16)
                {
                    error = $"Short fmt chunk ({chunkSize}).";
                    return false;
                }

                audioFormat = br.ReadInt16();
                channels = br.ReadInt16();
                sampleRate = br.ReadInt32();
                br.ReadInt32(); // byteRate
                br.ReadInt16(); // blockAlign
                bitsPerSample = br.ReadInt16();
                int remaining = chunkSize - 16;
                if (remaining > 0) fs.Seek(remaining, SeekOrigin.Current);
                foundFmt = true;
            }
            else if (chunkId == "data")
            {
                int count = chunkSize / sizeof(short);
                pcm = new short[count];
                for (int i = 0; i < count; i++)
                {
                    pcm[i] = br.ReadInt16();
                }
                foundData = true;
                break;
            }
            else
            {
                fs.Seek(chunkSize, SeekOrigin.Current);
            }

            if ((chunkSize & 1) != 0 && fs.Position < fs.Length)
            {
                fs.Seek(1, SeekOrigin.Current);
            }
        }

        if (!foundFmt || !foundData)
        {
            error = "Missing fmt or data chunk.";
            return false;
        }
        if (audioFormat != 1 || channels != 1 || bitsPerSample != 16)
        {
            error = $"Expected mono 16-bit PCM (fmt=1, ch=1, bits=16), got fmt={audioFormat}, ch={channels}, bits={bitsPerSample}.";
            return false;
        }

        return true;
    }

    private static (bool Passed, string Details) Test1_NativeSoundStructLayout()
    {
        var errors = new List<string>();
        int expectedStreamSize = IntPtr.Size == 8 ? 32 : 20;
        int expectedSoundSize = IntPtr.Size == 8 ? 40 : 24;

        int streamSize = Marshal.SizeOf<NativeAudioStream>();
        int soundSize = Marshal.SizeOf<NativeSound>();
        int bufferOff = (int)Marshal.OffsetOf<NativeAudioStream>(nameof(NativeAudioStream.Buffer));
        int processorOff = (int)Marshal.OffsetOf<NativeAudioStream>(nameof(NativeAudioStream.Processor));
        int sampleRateOff = (int)Marshal.OffsetOf<NativeAudioStream>(nameof(NativeAudioStream.SampleRate));
        int sampleSizeOff = (int)Marshal.OffsetOf<NativeAudioStream>(nameof(NativeAudioStream.SampleSize));
        int channelsOff = (int)Marshal.OffsetOf<NativeAudioStream>(nameof(NativeAudioStream.Channels));
        int frameCountOff = (int)Marshal.OffsetOf<NativeSound>(nameof(NativeSound.FrameCount));

        FailIf(errors, streamSize != expectedStreamSize, $"NativeAudioStream size={streamSize}, expected {expectedStreamSize}.");
        FailIf(errors, soundSize != expectedSoundSize, $"NativeSound size={soundSize}, expected {expectedSoundSize}.");
        FailIf(errors, bufferOff != 0, $"Buffer offset={bufferOff}, expected 0.");
        FailIf(errors, processorOff != IntPtr.Size, $"Processor offset={processorOff}, expected {IntPtr.Size}.");
        FailIf(errors, sampleRateOff != IntPtr.Size * 2, $"SampleRate offset={sampleRateOff}, expected {IntPtr.Size * 2}.");
        FailIf(errors, sampleSizeOff != sampleRateOff + 4, $"SampleSize offset={sampleSizeOff}.");
        FailIf(errors, channelsOff != sampleRateOff + 8, $"Channels offset={channelsOff}.");
        FailIf(errors, frameCountOff != expectedStreamSize, $"FrameCount offset={frameCountOff}, expected {expectedStreamSize}.");

        string details = $"AudioStream={streamSize}B (Processor@{processorOff}, SampleRate@{sampleRateOff}), Sound={soundSize}B (FrameCount@{frameCountOff})";
        return (errors.Count == 0, errors.Count == 0 ? details : string.Join(" | ", errors));
    }

    private static int CountZeroCrossings(short[] samples, int startIdx, int endIdx)
    {
        int crossings = 0;
        for (int i = Math.Max(startIdx + 1, 1); i < endIdx; i++)
        {
            if ((samples[i - 1] < 0 && samples[i] >= 0) ||
                (samples[i - 1] >= 0 && samples[i] < 0))
            {
                crossings++;
            }
        }
        return crossings;
    }

    private static (bool Passed, string Details) Test2_BakedSfxWavHeadersAndFormat()
    {
        var errors = new List<string>();
        string sfxDir = GetBakedSfxDir();
        FailIf(errors, !Directory.Exists(sfxDir), $"Baked SFX directory missing: {sfxDir}");
        if (errors.Count > 0)
            return (false, string.Join(" | ", errors));

        string[] wavs = Directory.GetFiles(sfxDir, "*.wav", SearchOption.TopDirectoryOnly);
        var keys = DiscoverBakedKeys(sfxDir);
        FailIf(errors, keys.Count < 119, $"Expected at least 119 base SFX keys, found {keys.Count}.");
        FailIf(errors, wavs.Length < 357, $"Expected at least 357 baked WAVs, found {wavs.Length}.");

        foreach (var kvp in keys)
        {
            FailIf(errors, kvp.Value.Count < BakedSoundBank.DefaultVariantCount,
                $"Key '{kvp.Key}' has only {kvp.Value.Count} variants (expected {BakedSoundBank.DefaultVariantCount}).");
        }

        string[] spotChecks = { "prism_chime.wav", "combat_block_break.wav", "vesper_orrery_beam.wav", "gravity_pull_hit.wav" };
        foreach (string fileName in spotChecks)
        {
            string full = Path.Combine(sfxDir, fileName);
            FailIf(errors, !File.Exists(full), $"Expected baked WAV missing: {fileName}");
            if (File.Exists(full))
            {
                if (!TryReadMono16BitPcmWav(full, out int sr, out short[] pcm, out string err))
                {
                    errors.Add($"{fileName}: {err}");
                }
                else
                {
                    FailIf(errors, sr != BakedSoundBank.ExpectedSampleRate, $"{fileName}: sampleRate={sr}, expected {BakedSoundBank.ExpectedSampleRate}.");
                    FailIf(errors, pcm.Length < 441, $"{fileName}: too short ({pcm.Length} samples).");
                }
            }
        }

        return (
            errors.Count == 0,
            errors.Count == 0
                ? $"Verified {keys.Count} base SFX keys across {wavs.Length} mono 16-bit 44100Hz WAVs"
                : string.Join(" | ", errors)
        );
    }

    private static (bool Passed, string Details) Test3_WithoutAudioDevice()
    {
        var errors = new List<string>();
        using var bank = new BakedSoundBank();
        bank.LoadFromDisk();

        FailIf(errors, Raylib.IsAudioDeviceReady(), "Expected audio device to be uninitialized before audio-device tests.");
        FailIf(errors, bank.LoadedCount != 0, $"Expected LoadedCount == 0 without audio device, got {bank.LoadedCount}.");
        FailIf(errors, bank.TryGet("default", out _), "Expected TryGet('default') to return false without audio device.");
        FailIf(errors, BakedSoundBank.IsSoundValid(default), "Expected default NativeSound to fail IsSoundValid.");

        return (errors.Count == 0, errors.Count == 0 ? "Gracefully skipped sound loading when audio device closed" : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test4_BakedSoundBankLoadsAllAndPlaysCleanly()
    {
        var errors = new List<string>();
        FailIf(errors, !Raylib.IsAudioDeviceReady(), "Raylib.InitAudioDevice() failed; IsAudioDeviceReady() is false.");
        if (errors.Count > 0)
            return (false, string.Join(" | ", errors));

        string sfxDir = GetBakedSfxDir();
        var expectedKeys = DiscoverBakedKeys(sfxDir);

        using var bank = new BakedSoundBank();
        bank.LoadFromDisk();

        FailIf(
            errors,
            bank.LoadedCount != expectedKeys.Count,
            $"Expected {expectedKeys.Count} loaded baked sounds, got {bank.LoadedCount}."
        );

        foreach (var kvp in expectedKeys)
        {
            string name = kvp.Key;
            FailIf(
                errors,
                bank.VariantCountFor(name) != kvp.Value.Count,
                $"Expected {kvp.Value.Count} variants for '{name}', got {bank.VariantCountFor(name)}."
            );

            if (!bank.TryGet(name, out NativeSound sound))
            {
                errors.Add($"Bank failed TryGet('{name}').");
                continue;
            }

            FailIf(errors, !BakedSoundBank.IsSoundValid(sound), $"Sound '{name}' failed IsSoundValid.");
            FailIf(errors, sound.Stream.Buffer == IntPtr.Zero, $"Sound '{name}' had null audio buffer.");
            FailIf(errors, sound.Stream.SampleRate == 0, $"Sound '{name}' had SampleRate=0.");
            FailIf(errors, sound.Stream.Channels == 0, $"Sound '{name}' had Channels=0.");
            FailIf(errors, sound.FrameCount == 0, $"Sound '{name}' had FrameCount=0.");

            NativeAudio.SetSoundVolume(sound, 0.0f);
            NativeAudio.SetSoundPitch(sound, 1.15f);
            bool beforePlay = NativeAudio.IsSoundPlaying(sound);
            NativeAudio.PlaySound(sound);
            bool duringPlay = NativeAudio.IsSoundPlaying(sound);
            NativeAudio.StopSound(sound);
            bool afterStop = NativeAudio.IsSoundPlaying(sound);

            FailIf(errors, beforePlay, $"Sound '{name}' reported playing before PlaySound.");
            FailIf(errors, !duringPlay, $"Sound '{name}' did not report playing after PlaySound.");
            FailIf(errors, afterStop, $"Sound '{name}' remained playing after StopSound.");
        }

        FailIf(errors, !bank.TryGet("PRISM_CHIME", out _), "Expected case-insensitive lookup for 'PRISM_CHIME'.");
        FailIf(errors, bank.TryGet("missing_sound_key", out _), "Unexpected hit for nonexistent sound key.");

        bank.Dispose();
        FailIf(errors, bank.LoadedCount != 0, $"Expected LoadedCount == 0 after Dispose(), got {bank.LoadedCount}.");

        return (
            errors.Count == 0,
            errors.Count == 0
                ? $"Loaded & played/stopped all {expectedKeys.Count} baked SFX keys cleanly"
                : string.Join(" | ", errors)
        );
    }

    private static (bool Passed, string Details) Test5_SoundHandlerDispatchAndDucking()
    {
        var errors = new List<string>();
        bool prevHeadless = PhysicsEngine.IsHeadlessThread;
        bool prevSuppress = PhysicsEngine.SuppressPresentation;
        bool prevTraining = PhysicsEngine.IsTrainingMode;

        PhysicsEngine.IsHeadlessThread = false;
        PhysicsEngine.SuppressPresentation = false;
        PhysicsEngine.IsTrainingMode = false;

        try
        {
            FailIf(errors, !Raylib.IsAudioDeviceReady(), "Expected Raylib audio device to be ready.");
            AppConfig config = new AppConfig();
            config.Sound.Volume = 100;
            EngineServices services = new EngineServices(config);
            services.ModManager.Initialize();

            int expectedCount = DiscoverBakedKeys(GetBakedSfxDir()).Count;
            using var handler = new SoundHandler(services.CreateGameData());
            handler.Volume = 0.001f;

            FailIf(
                errors,
                handler.BakedSoundCount != expectedCount,
                $"Expected SoundHandler to load {expectedCount} baked sounds, got {handler.BakedSoundCount}."
            );

            // 1. Direct PlayEx dispatch ("prism_chime")
            handler.PlayEx(null, "prism_chime", "sfx_world", pitch: 1.00f, volumeMult: 0.70f);
            FailIf(errors, !handler.IsBakedSoundPlaying("prism_chime"), "PlayEx('prism_chime') did not trigger native Raylib playback.");
            handler.StopBakedSound("prism_chime");

            // 2. Lua string dispatch ("cosmic_sub_drop")
            handler.PlayFromLua(null, DynValue.NewString("cosmic_sub_drop"));
            FailIf(errors, !handler.IsBakedSoundPlaying("cosmic_sub_drop"), "PlayFromLua('cosmic_sub_drop') did not trigger playback.");
            handler.StopBakedSound("cosmic_sub_drop");

            // 3. Lua config table dispatch with world bus ducking ("cosmic_recall")
            Script lua = new Script(CoreModules.Basic | CoreModules.Table);
            Table cfg = new Table(lua);
            cfg["sound"] = "cosmic_recall";
            cfg["bus"] = "sfx_character";
            cfg["pitch"] = 1.02;
            cfg["volume"] = 0.8;
            cfg["duck_world"] = 0.1;
            cfg["duck_frames"] = 5;

            float bgmBefore = handler.GetBusEffectiveVolume("bgm");
            handler.PlayFromLua(null, DynValue.NewTable(cfg));
            float bgmAfter = handler.GetBusEffectiveVolume("bgm");
            FailIf(errors, bgmAfter >= bgmBefore, $"Expected bgm bus ducking (before={bgmBefore:F6}, after={bgmAfter:F6}).");

            FailIf(errors, !handler.IsBakedSoundPlaying("cosmic_recall"), "PlayFromLua(table:'cosmic_recall') did not trigger playback.");
            handler.StopBakedSound("cosmic_recall");

            // 4. Missing sound falls back to "default" baked sound
            handler.PlayEx(null, "nonexistent_test_sound_xyz");
            FailIf(errors, !handler.IsBakedSoundPlaying("default"), "Missing sound fallback did not play baked 'default'.");
            handler.StopBakedSound("default");

            return (
                errors.Count == 0,
                errors.Count == 0
                    ? $"Dispatched PlayEx, PlayFromLua (string + table/ducking bgm={bgmBefore:F5}->{bgmAfter:F5}), and fallback cleanly"
                    : string.Join(" | ", errors)
            );
        }
        finally
        {
            PhysicsEngine.IsHeadlessThread = prevHeadless;
            PhysicsEngine.SuppressPresentation = prevSuppress;
            PhysicsEngine.IsTrainingMode = prevTraining;
        }
    }

    private static (bool Passed, string Details) Test6_SharedBankWavLoad()
    {
        var errors = new List<string>();
        FailIf(errors, !Raylib.IsAudioDeviceReady(), "Expected Raylib audio device to be ready.");

        EngineServices services = new EngineServices(new AppConfig());
        services.ModManager.Initialize();

        using var sharedBank = Character_Sounds.CreateSharedBank(services.ModManager);
        if (sharedBank.TryGetSound(SoundType.RoundStart, out NativeSound roundStart))
        {
            FailIf(errors, !NativeAudio.IsSoundValid(roundStart), "Loaded RoundStart.wav failed NativeAudio.IsSoundValid.");
            FailIf(errors, roundStart.Stream.SampleRate == 0, "Loaded RoundStart.wav has SampleRate=0.");
            FailIf(errors, roundStart.FrameCount == 0, "Loaded RoundStart.wav has FrameCount=0.");

            NativeAudio.SetSoundVolume(roundStart, 0.0f);
            NativeAudio.PlaySound(roundStart);
            bool playing = NativeAudio.IsSoundPlaying(roundStart);
            NativeAudio.StopSound(roundStart);
            FailIf(errors, !playing, "Loaded RoundStart.wav did not report IsSoundPlaying == true.");

            return (
                errors.Count == 0,
                errors.Count == 0
                    ? $"Loaded RoundStart.wav cleanly (sr={roundStart.Stream.SampleRate}, ch={roundStart.Stream.Channels}, frames={roundStart.FrameCount})"
                    : string.Join(" | ", errors)
            );
        }

        // Assets/Sounds/Shared has no .wav files: verify NativeAudio.LoadSound on a temp copy of baked prism_chime.wav
        string bakedSource = Path.Combine(BakedSoundBank.ResolveBakedSfxDirectory(services.ModManager), "prism_chime.wav");
        FailIf(errors, !File.Exists(bakedSource), $"Expected baked SFX source missing: {bakedSource}");
        if (errors.Count > 0)
            return (false, string.Join(" | ", errors));

        string tempWav = Path.Combine(Path.GetTempPath(), $"soundtest_roundstart_{Guid.NewGuid():N}.wav");
        try
        {
            File.Copy(bakedSource, tempWav, overwrite: true);

            NativeSound loaded = NativeAudio.LoadSound(tempWav);
            try
            {
                FailIf(errors, !NativeAudio.IsSoundValid(loaded), "NativeAudio.LoadSound failed IsSoundValid on temp WAV.");
                FailIf(errors, loaded.Stream.SampleRate == 0, "Temp WAV SampleRate == 0.");
                FailIf(errors, loaded.FrameCount == 0, "Temp WAV FrameCount == 0.");

                NativeAudio.SetSoundVolume(loaded, 0.0f);
                NativeAudio.PlaySound(loaded);
                bool playing = NativeAudio.IsSoundPlaying(loaded);
                NativeAudio.StopSound(loaded);
                FailIf(errors, !playing, "Temp WAV did not report IsSoundPlaying == true.");

                return (
                    errors.Count == 0,
                    errors.Count == 0
                        ? $"No disk RoundStart.wav present; verified temp WAV load/playback cleanly (sr={loaded.Stream.SampleRate}, frames={loaded.FrameCount})"
                        : string.Join(" | ", errors)
                );
            }
            finally
            {
                if (NativeAudio.IsSoundValid(loaded))
                {
                    NativeAudio.UnloadSound(loaded);
                }
            }
        }
        finally
        {
            try { if (File.Exists(tempWav)) File.Delete(tempWav); } catch { }
        }
    }

    private static (bool Passed, string Details) Test7_AllBakedSfxWavsValidPcm()
    {
        var errors = new List<string>();
        string sfxDir = GetBakedSfxDir();
        FailIf(errors, !Directory.Exists(sfxDir), $"Baked SFX directory missing: {sfxDir}");
        if (errors.Count > 0)
            return (false, string.Join(" | ", errors));

        string[] wavFiles = Directory.GetFiles(sfxDir, "*.wav", SearchOption.TopDirectoryOnly);
        Array.Sort(wavFiles, StringComparer.OrdinalIgnoreCase);

        int checkedCount = 0;
        int maxAllowedPeak = (int)Math.Ceiling(short.MaxValue * 0.85f);

        foreach (string wavPath in wavFiles)
        {
            string fileName = Path.GetFileName(wavPath);
            string baseKey = BakedSoundBank.GetBaseKeyFromFileName(Path.GetFileNameWithoutExtension(wavPath));
            bool isZeroLatencyImpact =
                baseKey.Contains("hit", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("hurt", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("block", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("slam", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("shotgun", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("impact", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("explode", StringComparison.OrdinalIgnoreCase) ||
                baseKey.Contains("blast", StringComparison.OrdinalIgnoreCase);

            if (!TryReadMono16BitPcmWav(wavPath, out int sr, out short[] pcm, out string parseErr))
            {
                errors.Add($"{fileName}: {parseErr}");
                continue;
            }
            checkedCount++;

            if (sr != BakedSoundBank.ExpectedSampleRate)
            {
                errors.Add($"{fileName}: sampleRate={sr}, expected {BakedSoundBank.ExpectedSampleRate}.");
                continue;
            }
            if (pcm.Length < 441)
            {
                errors.Add($"{fileName}: too short ({pcm.Length} samples).");
                continue;
            }

            int peak = 0;
            double sumSq = 0.0;
            int atMax = 0;
            for (int i = 0; i < pcm.Length; i++)
            {
                int abs = Math.Abs((int)pcm[i]);
                if (abs > peak) peak = abs;
                if (abs >= short.MaxValue - 2) atMax++;
                sumSq += pcm[i] * (double)pcm[i];
            }
            double rms = Math.Sqrt(sumSq / pcm.Length);

            FailIf(errors, peak < 2500, $"{fileName} peak too quiet ({peak}).");
            FailIf(errors, peak > maxAllowedPeak, $"{fileName} exceeded 0.85 headroom ceiling ({peak} > {maxAllowedPeak}).");
            FailIf(errors, rms < 400.0, $"{fileName} RMS too low ({rms:F1}).");
            FailIf(errors, atMax > pcm.Length / 10, $"{fileName} clipped heavily ({atMax}/{pcm.Length} samples at rail).");
            FailIf(errors, Math.Abs((int)pcm[^1]) > 250, $"{fileName} tail not tapered near 0 ({pcm[^1]}).");

            if (isZeroLatencyImpact)
            {
                int first5MsSamples = Math.Min(pcm.Length, (int)(sr * 0.005f));
                int attackPeak = 0;
                for (int i = 0; i < first5MsSamples; i++)
                {
                    int abs = Math.Abs((int)pcm[i]);
                    if (abs > attackPeak) attackPeak = abs;
                }
                FailIf(errors, attackPeak < 1200, $"Impact '{fileName}' lacked zero-latency 5ms attack transient (peak={attackPeak}).");
            }
        }

        return (
            errors.Count == 0,
            errors.Count == 0
                ? $"Validated non-silent/non-clipped PCM across {checkedCount} baked WAV files"
                : string.Join(" | ", errors)
        );
    }

    private static (bool Passed, string Details) Test8_CombatSoundTypesAndFallback()
    {
        var errors = new List<string>();
        bool prevHeadless = PhysicsEngine.IsHeadlessThread;
        bool prevSuppress = PhysicsEngine.SuppressPresentation;
        bool prevTraining = PhysicsEngine.IsTrainingMode;

        PhysicsEngine.IsHeadlessThread = false;
        PhysicsEngine.SuppressPresentation = false;
        PhysicsEngine.IsTrainingMode = false;

        try
        {
            FailIf(errors, !Raylib.IsAudioDeviceReady(), "Expected Raylib audio device to be ready.");
            AppConfig config = new AppConfig();
            config.Sound.Volume = 100;
            EngineServices services = new EngineServices(config);
            services.ModManager.Initialize();

            using var handler = new SoundHandler(services.CreateGameData());
            handler.Volume = 0.001f;

            void AssertSoundTypeRoutes(SoundType type, string expectedKey)
            {
                FailIf(errors, handler.BakedVariantCountFor(expectedKey) != BakedSoundBank.DefaultVariantCount, $"Missing variants for '{expectedKey}'.");
                handler.StopBakedSound(expectedKey);
                handler.PlaySound(null, type);
                FailIf(errors, !handler.IsBakedSoundPlaying(expectedKey), $"SoundType.{type} did not route to '{expectedKey}'.");
                handler.StopBakedSound(expectedKey);
            }

            AssertSoundTypeRoutes(SoundType.Hurt, "combat_hurt");
            AssertSoundTypeRoutes(SoundType.Block, "combat_block");
            AssertSoundTypeRoutes(SoundType.BlockBreak, "combat_block_break");
            AssertSoundTypeRoutes(SoundType.OnCounter, "combat_counter");
            AssertSoundTypeRoutes(SoundType.Death, "combat_ko");

            handler.StopBakedSound("combat_hurt_light");
            handler.PlayHitSound(null, 8);
            FailIf(errors, !handler.IsBakedSoundPlaying("combat_hurt_light"), "PlayHitSound(damage: 8) did not trigger 'combat_hurt_light'.");
            handler.StopBakedSound("combat_hurt_light");

            handler.StopBakedSound("combat_hurt");
            handler.PlayHitSound(null, 16);
            FailIf(errors, !handler.IsBakedSoundPlaying("combat_hurt"), "PlayHitSound(damage: 16) did not trigger 'combat_hurt'.");
            handler.StopBakedSound("combat_hurt");

            handler.StopBakedSound("combat_hurt_heavy");
            handler.PlayHitSound(null, isHeavy: true);
            FailIf(errors, !handler.IsBakedSoundPlaying("combat_hurt_heavy"), "PlayHitSound(isHeavy: true) did not trigger 'combat_hurt_heavy'.");
            handler.StopBakedSound("combat_hurt_heavy");

            // Lua table jitter configuration
            Script jitterLua = new Script(CoreModules.Basic | CoreModules.Table);
            Table jitterTbl = new Table(jitterLua);
            jitterTbl["sound"] = "brawler_jab_hit";
            jitterTbl["pitch"] = 1.02;
            jitterTbl["volume"] = 0.82;
            jitterTbl["pitch_jitter"] = 0.06;
            jitterTbl["volume_jitter"] = 0.05;
            handler.StopBakedSound("brawler_jab_hit");
            handler.PlayFromLua(null, DynValue.NewTable(jitterTbl));
            FailIf(errors, !handler.IsBakedSoundPlaying("brawler_jab_hit"), "PlayFromLua with pitch_jitter/volume_jitter did not trigger 'brawler_jab_hit'.");
            handler.StopBakedSound("brawler_jab_hit");

            handler.StopBakedSound("default");

            handler.PlaySound(null, SoundType.CustomOnHit);
            FailIf(errors, handler.IsBakedSoundPlaying("default"), "SoundType.CustomOnHit should not play generic 'default' fallback.");

            handler.PlaySkillSound((Character?)null, "nonexistent_custom_skill", allowFallback: false);
            FailIf(errors, handler.IsBakedSoundPlaying("default"), "PlaySkillSound(allowFallback: false) should stay silent when missing.");

            handler.PlaySkillSound((Character?)null, "nonexistent_custom_skill", allowFallback: true);
            FailIf(errors, !handler.IsBakedSoundPlaying("default"), "PlaySkillSound(allowFallback: true) should play 'default' fallback.");
            handler.StopBakedSound("default");

            // Legacy 'synth' key in Lua table compatibility
            Script lua = new Script(CoreModules.Basic | CoreModules.Table);
            Table legacyTbl = new Table(lua);
            legacyTbl["synth"] = "cyber_bow_twang";
            handler.StopBakedSound("cyber_bow_twang");
            handler.PlayFromLua(null, DynValue.NewTable(legacyTbl));
            FailIf(errors, !handler.IsBakedSoundPlaying("cyber_bow_twang"), "PlayFromLua legacy 'synth' key failed to trigger 'cyber_bow_twang'.");
            handler.StopBakedSound("cyber_bow_twang");

            return (
                errors.Count == 0,
                errors.Count == 0
                    ? "Verified Hurt/HeavyHurt/Block/BlockBreak/Counter/KO routing, CustomOnHit/allowFallback suppression, and legacy 'synth' key"
                    : string.Join(" | ", errors)
            );
        }
        finally
        {
            PhysicsEngine.IsHeadlessThread = prevHeadless;
            PhysicsEngine.SuppressPresentation = prevSuppress;
            PhysicsEngine.IsTrainingMode = prevTraining;
        }
    }

    private static (bool Passed, string Details) Test9_AllCharacterLuaScriptsValid()
    {
        var errors = new List<string>();
        string charDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts", "characters");
        FailIf(errors, !Directory.Exists(charDir), $"Characters directory missing: {charDir}");
        if (errors.Count > 0)
            return (false, string.Join(" | ", errors));

        string[] luaFiles = Directory.GetFiles(charDir, "*.lua");
        Array.Sort(luaFiles, StringComparer.OrdinalIgnoreCase);
        FailIf(errors, luaFiles.Length == 0, "Expected at least one character .lua file.");

        var validSet = new HashSet<string>(DiscoverBakedKeys(GetBakedSfxDir()).Keys, StringComparer.OrdinalIgnoreCase);
        FailIf(errors, validSet.Count == 0, "Expected baked SFX keys in Assets/Sounds/SFX.");

        var soundPattern = new Regex(@"sound\s*=\s*""([^""]+)""", RegexOptions.Compiled);
        var pitchPattern = new Regex(@"\bpitch\s*=\s*([0-9]*\.?[0-9]+)", RegexOptions.Compiled);
        var brokenSynthPattern = new Regex(@"\bsynth\s*=", RegexOptions.Compiled);

        int totalRefs = 0;
        int totalPitches = 0;
        foreach (string file in luaFiles)
        {
            string name = Path.GetFileName(file);
            string text = File.ReadAllText(file);

            if (brokenSynthPattern.IsMatch(text))
            {
                errors.Add($"{name}: still uses broken 'synth =' key instead of 'sound ='.");
            }

            MatchCollection matches = soundPattern.Matches(text);
            if (matches.Count == 0)
            {
                errors.Add($"{name}: contains zero 'sound = \"...\"' entries.");
                continue;
            }

            foreach (Match m in matches)
            {
                string key = m.Groups[1].Value;
                totalRefs++;
                if (!validSet.Contains(key))
                {
                    errors.Add($"{name}: references missing baked SFX '{key}'.");
                }
            }

            foreach (Match pm in pitchPattern.Matches(text))
            {
                if (double.TryParse(pm.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double p))
                {
                    totalPitches++;
                    if (p < 0.80 || p > 1.05)
                    {
                        errors.Add($"{name}: pitch literal {p.ToString("F2", CultureInfo.InvariantCulture)} outside [0.80, 1.05].");
                    }
                }
            }
        }

        return (
            errors.Count == 0,
            errors.Count == 0
                ? $"Verified {luaFiles.Length} character Lua scripts, {totalRefs} baked sound references, and {totalPitches} pitch literals in [0.80, 1.05]"
                : string.Join(" | ", errors)
        );
    }

    private static (bool Passed, string Details) Test10_CombatPresetsNotHighPitched()
    {
        var errors = new List<string>();
        var allowlist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "prism_chime",
            "combat_heal",
            "holy_bell",
            "time_tick",
            "vesper_ricochet_ping",
            "priest_lux_telegraph",
            "ui_click",
            "ui_hit",
            "ui_locked"
        };

        const int FrameSize = 1024;
        string sfxDir = GetBakedSfxDir();
        var keys = DiscoverBakedKeys(sfxDir);
        var results = new List<(string Name, double WeightedHz)>();

        foreach (string preset in keys.Keys)
        {
            string wavPath = Path.Combine(sfxDir, $"{preset}.wav");
            if (!TryReadMono16BitPcmWav(wavPath, out int sr, out short[] pcm, out string err))
            {
                errors.Add($"{preset}.wav: {err}");
                continue;
            }

            double weightedSum = 0.0;
            double weightSum = 0.0;

            int frameCount = Math.Max(1, pcm.Length / FrameSize);
            for (int f = 0; f < frameCount; f++)
            {
                int start = f * FrameSize;
                int end = Math.Min(pcm.Length, start + FrameSize);
                int len = end - start;
                if (len < 2) continue;

                int crossings = CountZeroCrossings(pcm, start, end);
                double zcrHz = crossings * sr / (2.0 * len);

                double sumSq = 0.0;
                for (int i = start; i < end; i++)
                {
                    sumSq += pcm[i] * (double)pcm[i];
                }
                double rmsSq = sumSq / len;

                weightedSum += zcrHz * rmsSq;
                weightSum += rmsSq;
            }

            double weightedHz = weightSum > 0.0 ? weightedSum / weightSum : 0.0;
            results.Add((preset, weightedHz));

            if (!allowlist.Contains(preset) && weightedHz > 2800.0)
            {
                errors.Add($"Preset '{preset}' weighted ZCR {weightedHz:F0} Hz > 2800 Hz.");
            }
        }

        results.Sort((a, b) => b.WeightedHz.CompareTo(a.WeightedHz));
        int topCount = Math.Min(10, results.Count);
        var topParts = new List<string>(topCount);
        for (int i = 0; i < topCount; i++)
        {
            topParts.Add($"{results[i].Name}={results[i].WeightedHz:F0}Hz");
        }

        return (
            errors.Count == 0,
            errors.Count == 0
                ? $"Top 10 brightest: {string.Join(", ", topParts)}"
                : string.Join(" | ", errors) + $" | Top 10: {string.Join(", ", topParts)}"
        );
    }
}
