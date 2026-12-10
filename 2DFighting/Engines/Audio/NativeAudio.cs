using System;
using System.Runtime.InteropServices;
using Raylib_cs;

[StructLayout(LayoutKind.Sequential)]
public struct NativeAudioStream
{
    public IntPtr Buffer;
    public IntPtr Processor;
    public uint SampleRate;
    public uint SampleSize;
    public uint Channels;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeSound
{
    public NativeAudioStream Stream;
    public uint FrameCount;
}

/// <summary>
/// Direct P/Invoke bindings for Raylib audio structs that match the bundled native raylib binary
/// (which includes <c>rAudioProcessor* processor</c> inside <c>AudioStream</c>, omitted by Raylib-cs 4.2.0).
/// </summary>
public static class NativeAudio
{
    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LoadSoundFromWave")]
    public static extern NativeSound LoadSoundFromWave(Wave wave);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LoadSound")]
    public static extern NativeSound LoadSound([MarshalAs(UnmanagedType.LPUTF8Str)] string fileName);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "UnloadSound")]
    public static extern void UnloadSound(NativeSound sound);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "PlaySound")]
    public static extern void PlaySound(NativeSound sound);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "StopSound")]
    public static extern void StopSound(NativeSound sound);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SetSoundVolume")]
    public static extern void SetSoundVolume(NativeSound sound, float volume);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SetSoundPitch")]
    public static extern void SetSoundPitch(NativeSound sound, float pitch);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl, EntryPoint = "IsSoundPlaying")]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool IsSoundPlaying(NativeSound sound);

    public static bool IsSoundValid(NativeSound sound)
    {
        return Raylib.IsAudioDeviceReady()
            && sound.Stream.Buffer != IntPtr.Zero
            && sound.FrameCount > 0
            && sound.Stream.SampleRate > 0;
    }
}
