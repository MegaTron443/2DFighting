using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MoonSharp.Interpreter;
using Raylib_cs;

public static class SoundBankTests
{
    public static int RunAll()
    {
        var deviceFreeTests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("NativeSoundStructLayout_MatchesRaylibNativeABI", Test1_NativeSoundStructLayout),
            ("GenerateSineSweepPcm_ValidEnvelopeBoundsAndFrequencySweep", Test2_GenerateSineSweepPcm),
            ("ProceduralSoundBank_WithoutAudioDevice_HandlesGracefully", Test3_WithoutAudioDevice),
        };

        var audioDeviceTests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("ProceduralSoundBank_GenerateDefaults_LoadsAllSoundsAndPlaysCleanly", Test4_GenerateDefaultsAndPlayback),
            ("SoundHandler_DispatchesProceduralLuaTableAndFallbackSounds", Test5_SoundHandlerDispatchAndDucking),
            ("CharacterSounds_SharedBankWavLoad_ProducesValidNativeSound", Test6_SharedBankWavLoad),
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

    private static (bool Passed, string Details) Test2_GenerateSineSweepPcm()
    {
        var errors = new List<string>();

        short[] upSweep = ProceduralSoundBank.GenerateSineSweepPcm(startHz: 880f, endHz: 1480f, durationSec: 0.12f, volume: 0.65f);
        int expectedLen = (int)(ProceduralSoundBank.SampleRate * 0.12f);
        FailIf(errors, upSweep.Length != expectedLen, $"Expected {expectedLen} samples, got {upSweep.Length}.");

        int mid = upSweep.Length / 2;
        int upFirstHalf = CountZeroCrossings(upSweep, 0, mid);
        int upSecondHalf = CountZeroCrossings(upSweep, mid, upSweep.Length);
        FailIf(errors, upSecondHalf <= upFirstHalf, $"Upward sweep should increase zero-crossings: first={upFirstHalf}, second={upSecondHalf}.");

        short[] downSweep = ProceduralSoundBank.GenerateSineSweepPcm(startHz: 420f, endHz: 260f, durationSec: 0.20f, volume: 0.80f);
        int downMid = downSweep.Length / 2;
        int downFirstHalf = CountZeroCrossings(downSweep, 0, downMid);
        int downSecondHalf = CountZeroCrossings(downSweep, downMid, downSweep.Length);
        FailIf(errors, downSecondHalf >= downFirstHalf, $"Downward sweep should decrease zero-crossings: first={downFirstHalf}, second={downSecondHalf}.");

        int peak = 0;
        double sumSq = 0.0;
        for (int i = 0; i < downSweep.Length; i++)
        {
            int abs = Math.Abs((int)downSweep[i]);
            if (abs > peak) peak = abs;
            sumSq += downSweep[i] * (double)downSweep[i];
        }
        double rms = Math.Sqrt(sumSq / downSweep.Length);

        FailIf(errors, peak < 15000, $"Expected audible peak amplitude, got {peak}.");
        FailIf(errors, rms < 5000.0, $"Expected non-silent RMS, got {rms:F1}.");
        FailIf(errors, downSweep[0] != 0, $"Attack envelope should start at 0, got {downSweep[0]}.");
        FailIf(errors, Math.Abs(downSweep[^1]) > 150, $"Cosine decay should taper near 0 at end, got {downSweep[^1]}.");

        short[] clamped = ProceduralSoundBank.GenerateSineSweepPcm(startHz: -10f, endHz: 0f, durationSec: 0.01f, volume: 3.5f);
        FailIf(errors, clamped.Length == 0, "Clamped edge-case sweep should still generate samples cleanly.");

        string details = $"UpZCR={upFirstHalf}->{upSecondHalf}, DownZCR={downFirstHalf}->{downSecondHalf}, Peak={peak}, RMS={rms:F0}";
        return (errors.Count == 0, errors.Count == 0 ? details : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test3_WithoutAudioDevice()
    {
        var errors = new List<string>();
        using var bank = new ProceduralSoundBank();
        bank.GenerateDefaults();
        NativeSound uninitSound = ProceduralSoundBank.CreateSineSweepSound(420f, 260f, 0.10f, 0.50f);

        FailIf(errors, Raylib.IsAudioDeviceReady(), "Expected audio device to be uninitialized before audio-device tests.");
        FailIf(errors, bank.LoadedCount != 0, $"Expected LoadedCount == 0 without audio device, got {bank.LoadedCount}.");
        FailIf(errors, bank.TryGet("default", out _), "Expected TryGet('default') to return false without audio device.");
        FailIf(errors, ProceduralSoundBank.IsSoundValid(uninitSound), "Expected uninitialized sound to fail IsSoundValid.");

        return (errors.Count == 0, errors.Count == 0 ? "Gracefully skipped sound creation when audio device closed" : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test4_GenerateDefaultsAndPlayback()
    {
        var errors = new List<string>();
        FailIf(errors, !Raylib.IsAudioDeviceReady(), "Raylib.InitAudioDevice() failed; IsAudioDeviceReady() is false.");
        if (errors.Count > 0)
        {
            return (false, string.Join(" | ", errors));
        }

        using var bank = new ProceduralSoundBank();
        bank.GenerateDefaults();

        FailIf(
            errors,
            bank.LoadedCount != ProceduralSoundBank.DefaultSoundNames.Length,
            $"Expected {ProceduralSoundBank.DefaultSoundNames.Length} loaded defaults, got {bank.LoadedCount}."
        );

        foreach (string name in ProceduralSoundBank.DefaultSoundNames)
        {
            if (!bank.TryGet(name, out NativeSound sound))
            {
                errors.Add($"Bank failed TryGet('{name}').");
                continue;
            }

            FailIf(errors, !ProceduralSoundBank.IsSoundValid(sound), $"Sound '{name}' failed IsSoundValid.");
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
                ? $"Loaded & played/stopped all {ProceduralSoundBank.DefaultSoundNames.Length} procedural sounds cleanly"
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

            using var handler = new SoundHandler(services.CreateGameData());
            handler.Volume = 0.001f;

            FailIf(
                errors,
                handler.ProceduralSoundCount != ProceduralSoundBank.DefaultSoundNames.Length,
                $"Expected SoundHandler to register {ProceduralSoundBank.DefaultSoundNames.Length} procedural sounds, got {handler.ProceduralSoundCount}."
            );

            // 1. Direct PlayEx dispatch ("prism_chime")
            handler.PlayEx(null, "prism_chime", "sfx_world", pitch: 1.15f, volumeMult: 0.70f);
            if (!handler.TryGetProceduralSound("prism_chime", out NativeSound chime))
            {
                errors.Add("TryGetProceduralSound('prism_chime') returned false.");
            }
            else
            {
                FailIf(errors, !NativeAudio.IsSoundPlaying(chime), "PlayEx('prism_chime') did not trigger native Raylib playback.");
                NativeAudio.StopSound(chime);
            }

            // 2. Lua string dispatch ("cosmic_sub_drop")
            handler.PlayFromLua(null, DynValue.NewString("cosmic_sub_drop"));
            if (!handler.TryGetProceduralSound("cosmic_sub_drop", out NativeSound subDrop))
            {
                errors.Add("TryGetProceduralSound('cosmic_sub_drop') returned false.");
            }
            else
            {
                FailIf(errors, !NativeAudio.IsSoundPlaying(subDrop), "PlayFromLua('cosmic_sub_drop') did not trigger playback.");
                NativeAudio.StopSound(subDrop);
            }

            // 3. Lua config table dispatch with world bus ducking ("cosmic_recall")
            Script lua = new Script(CoreModules.Basic | CoreModules.Table);
            Table cfg = new Table(lua);
            cfg["sound"] = "cosmic_recall";
            cfg["bus"] = "sfx_character";
            cfg["pitch"] = 1.4;
            cfg["volume"] = 0.8;
            cfg["duck_world"] = 0.1;
            cfg["duck_frames"] = 5;

            float bgmBefore = handler.GetBusEffectiveVolume("bgm");
            handler.PlayFromLua(null, DynValue.NewTable(cfg));
            float bgmAfter = handler.GetBusEffectiveVolume("bgm");
            FailIf(errors, bgmAfter >= bgmBefore, $"Expected bgm bus ducking (before={bgmBefore:F6}, after={bgmAfter:F6}).");

            if (!handler.TryGetProceduralSound("cosmic_recall", out NativeSound recall))
            {
                errors.Add("TryGetProceduralSound('cosmic_recall') returned false.");
            }
            else
            {
                FailIf(errors, !NativeAudio.IsSoundPlaying(recall), "PlayFromLua(table:'cosmic_recall') did not trigger playback.");
                NativeAudio.StopSound(recall);
            }

            // 4. Missing sound falls back to "default" procedural sound
            handler.PlayEx(null, "nonexistent_test_sound_xyz");
            if (!handler.TryGetProceduralSound("default", out NativeSound fallback))
            {
                errors.Add("TryGetProceduralSound('default') returned false.");
            }
            else
            {
                FailIf(errors, !NativeAudio.IsSoundPlaying(fallback), "Missing sound fallback did not play procedural 'default'.");
                NativeAudio.StopSound(fallback);
            }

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
        if (!sharedBank.TryGetSound(SoundType.RoundStart, out NativeSound roundStart))
        {
            errors.Add("Shared sound bank did not load Assets/Sounds/Shared/RoundStart.wav under SoundType.RoundStart.");
        }
        else
        {
            FailIf(errors, !NativeAudio.IsSoundValid(roundStart), "Loaded RoundStart.wav failed NativeAudio.IsSoundValid.");
            FailIf(errors, roundStart.Stream.SampleRate == 0, "Loaded RoundStart.wav has SampleRate=0.");
            FailIf(errors, roundStart.FrameCount == 0, "Loaded RoundStart.wav has FrameCount=0.");

            NativeAudio.SetSoundVolume(roundStart, 0.0f);
            NativeAudio.PlaySound(roundStart);
            bool playing = NativeAudio.IsSoundPlaying(roundStart);
            NativeAudio.StopSound(roundStart);
            FailIf(errors, !playing, "Loaded RoundStart.wav did not report IsSoundPlaying == true.");

            if (errors.Count == 0)
            {
                return (true, $"Loaded RoundStart.wav cleanly (sr={roundStart.Stream.SampleRate}, ch={roundStart.Stream.Channels}, frames={roundStart.FrameCount})");
            }
        }

        return (false, string.Join(" | ", errors));
    }
}
