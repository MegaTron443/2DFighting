using System;
using System.Collections.Generic;
using System.IO;
using Raylib_cs;

/// <summary>
/// Runtime SFX loader backed by pre-baked 44.1kHz mono WAV files under Assets/Sounds/SFX/.
/// Groups base files ({name}.wav) and variant files ({name}_v1.wav, {name}_v2.wav, ...) per key
/// and supports ModManager overlay priority without altering sound lookup semantics.
/// </summary>
public class BakedSoundBank : IDisposable
{
    public const int ExpectedSampleRate = 44100;
    public const int DefaultVariantCount = 3;

    private readonly Dictionary<string, NativeSound> _sounds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, NativeSound[]> _variants = new(StringComparer.OrdinalIgnoreCase);

    public int LoadedCount => _sounds.Count;

    public static bool IsSoundValid(NativeSound sound) => NativeAudio.IsSoundValid(sound);

    public int VariantCountFor(string name) => _variants.TryGetValue(name, out var arr) ? arr.Length : 0;

    public static string GetBaseKeyFromFileName(string fileNameWithoutExt)
    {
        if (string.IsNullOrEmpty(fileNameWithoutExt))
            return string.Empty;

        int vIdx = fileNameWithoutExt.LastIndexOf("_v", StringComparison.OrdinalIgnoreCase);
        if (vIdx > 0 && vIdx + 2 < fileNameWithoutExt.Length)
        {
            bool allDigits = true;
            for (int i = vIdx + 2; i < fileNameWithoutExt.Length; i++)
            {
                if (!char.IsAsciiDigit(fileNameWithoutExt[i]))
                {
                    allDigits = false;
                    break;
                }
            }

            if (allDigits)
            {
                return fileNameWithoutExt[..vIdx];
            }
        }

        return fileNameWithoutExt;
    }

    private static int GetVariantOrder(string fileNameWithoutExt, string baseKey)
    {
        if (string.Equals(fileNameWithoutExt, baseKey, StringComparison.OrdinalIgnoreCase))
            return 0;

        if (fileNameWithoutExt.Length > baseKey.Length + 2 &&
            int.TryParse(fileNameWithoutExt[(baseKey.Length + 2)..], out int idx))
        {
            return idx;
        }

        return int.MaxValue;
    }

    public static string ResolveBakedSfxDirectory(ModManager? modManager)
    {
        if (modManager != null)
        {
            var matches = modManager.ResolveDirectories("Assets", "Sounds", "SFX");
            if (matches.Count > 0)
                return matches[0];
        }

        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds", "SFX");
    }

    public void LoadFromDisk(ModManager? modManager = null)
    {
        Dispose();

        if (!Raylib.IsAudioDeviceReady())
        {
            DiagnosticsLogger.LogSilentIssueOnce(
                "baked_sfx_audio_not_ready",
                "Audio device is not ready; baked SFX were not loaded.",
                LogSeverity.Warning
            );
            return;
        }

        List<string> candidateDirs = modManager != null
            ? modManager.ResolveDirectories("Assets", "Sounds", "SFX")
            : new List<string>();

        string fallbackDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds", "SFX");
        if (candidateDirs.Count == 0 && Directory.Exists(fallbackDir))
        {
            candidateDirs.Add(fallbackDir);
        }

        if (candidateDirs.Count == 0)
        {
            DiagnosticsLogger.LogSilentIssueOnce(
                "baked_sfx_dir_missing",
                $"Baked SFX directory not found (checked '{fallbackDir}').",
                LogSeverity.Warning
            );
            return;
        }

        var filesByKey = new Dictionary<string, List<(int Order, string Path)>>(StringComparer.OrdinalIgnoreCase);

        foreach (string dir in candidateDirs)
        {
            if (!Directory.Exists(dir))
                continue;

            string[] wavFiles = Directory.GetFiles(dir, "*.wav", SearchOption.TopDirectoryOnly);
            Array.Sort(wavFiles, StringComparer.OrdinalIgnoreCase);

            var dirGrouped = new Dictionary<string, List<(int Order, string Path)>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < wavFiles.Length; i++)
            {
                string filePath = wavFiles[i];
                string stem = Path.GetFileNameWithoutExtension(filePath);
                string baseKey = GetBaseKeyFromFileName(stem);
                if (string.IsNullOrEmpty(baseKey))
                    continue;

                if (!dirGrouped.TryGetValue(baseKey, out var list))
                {
                    list = new List<(int Order, string Path)>();
                    dirGrouped[baseKey] = list;
                }

                list.Add((GetVariantOrder(stem, baseKey), filePath));
            }

            foreach (var kvp in dirGrouped)
            {
                // Higher-priority roots (mods) win per base key without dropping un-overridden vanilla keys.
                if (!filesByKey.ContainsKey(kvp.Key))
                {
                    kvp.Value.Sort(static (a, b) =>
                    {
                        int cmp = a.Order.CompareTo(b.Order);
                        return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Path, b.Path);
                    });
                    filesByKey[kvp.Key] = kvp.Value;
                }
            }
        }

        foreach (var kvp in filesByKey)
        {
            var loaded = new List<NativeSound>(kvp.Value.Count);
            for (int i = 0; i < kvp.Value.Count; i++)
            {
                NativeSound s = NativeAudio.LoadSound(kvp.Value[i].Path);
                if (IsSoundValid(s))
                {
                    loaded.Add(s);
                }
            }

            if (loaded.Count > 0)
            {
                NativeSound[] arr = loaded.ToArray();
                _variants[kvp.Key] = arr;
                _sounds[kvp.Key] = arr[0];
            }
        }
    }

    public bool TryGet(string name, out NativeSound sound)
    {
        if (_sounds.TryGetValue(name, out sound) && IsSoundValid(sound))
            return true;

        sound = default;
        return false;
    }

    public bool TryGetRandomVariant(string name, Random rng, out NativeSound sound)
    {
        if (_variants.TryGetValue(name, out var arr) && arr.Length > 0)
        {
            int idx = rng.Next(arr.Length);
            sound = arr[idx];
            if (IsSoundValid(sound))
                return true;
        }

        sound = default;
        return false;
    }

    public bool IsAnyVariantPlaying(string name)
    {
        if (!_variants.TryGetValue(name, out var arr))
            return false;

        for (int i = 0; i < arr.Length; i++)
        {
            if (IsSoundValid(arr[i]) && NativeAudio.IsSoundPlaying(arr[i]))
                return true;
        }
        return false;
    }

    public void StopAllVariants(string name)
    {
        if (!_variants.TryGetValue(name, out var arr))
            return;

        for (int i = 0; i < arr.Length; i++)
        {
            if (IsSoundValid(arr[i]))
            {
                NativeAudio.StopSound(arr[i]);
            }
        }
    }

    public void Dispose()
    {
        foreach (var arr in _variants.Values)
        {
            for (int i = 0; i < arr.Length; i++)
            {
                if (IsSoundValid(arr[i]))
                {
                    NativeAudio.StopSound(arr[i]);
                    NativeAudio.UnloadSound(arr[i]);
                }
            }
        }
        _variants.Clear();
        _sounds.Clear();
    }
}
