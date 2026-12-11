using System;
using System.Numerics;
using Raylib_cs;

public enum VFXPreset
{
    HitSpark,
    HeavyHitSpark,
    BlockSpark,
    BlockBreak,
    CounterFlash,
    Shockwave,
    Explosion,
    Dust,
    HealGlow,
    Afterimage,
    SlashArc,
}

public class VFXInstance
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Elapsed;
    public float Lifetime;
    public float StartRadiusPx;
    public float EndRadiusPx;
    public Color PrimaryColor;
    public Color SecondaryColor;
    public VFXPreset Preset;
    public bool FacingRight;

    public Texture2D? SpriteSheet;
    public int FrameCount;
    public int FrameWidth;
    public int FrameHeight;
    public float RotationDeg;
    public bool FlipY;
    public uint Seed;
    public IVFXRenderer? Renderer { get; set; }

    public bool IsActive => Elapsed < Lifetime;
    public float Progress => Lifetime > 0f ? Math.Clamp(Elapsed / Lifetime, 0f, 1f) : 1f;
}

public readonly struct VFXRenderContext
{
    public VFXInstance Instance { get; }
    public float ScreenHeight { get; }
    public float GroundY { get; }
    public ShaderManager Shaders { get; }
    public float Progress { get; }
    public float EaseOut { get; }
    public float Fade { get; }
    public byte Alpha { get; }
    public float Radius { get; }
    public Color Primary { get; }
    public Color Secondary { get; }

    public VFXRenderContext(VFXInstance instance, float screenHeight, float groundY, ShaderManager shaders)
    {
        Instance = instance;
        ScreenHeight = screenHeight;
        GroundY = groundY;
        Shaders = shaders;
        Progress = instance.Progress;
        EaseOut = 1f - MathF.Pow(1f - Progress, 3f);
        Fade = Math.Clamp(1f - Progress, 0f, 1f);
        Alpha = (byte)(255 * Fade);
        Radius = instance.StartRadiusPx + ((instance.EndRadiusPx - instance.StartRadiusPx) * EaseOut);
        Primary = new Color(instance.PrimaryColor.r, instance.PrimaryColor.g, instance.PrimaryColor.b, Alpha);
        Secondary = new Color(instance.SecondaryColor.r, instance.SecondaryColor.g, instance.SecondaryColor.b, Alpha);
    }

    public static float Hash01(uint n)
    {
        n = (n ^ 61u) ^ (n >> 16);
        n *= 9u;
        n ^= n >> 4;
        n *= 0x27d4eb2du;
        n ^= n >> 15;
        return (n & 0x00FFFFFFu) / 16777215f;
    }
}

public interface IVFXRenderer
{
    BlendMode PreferredBlendMode => BlendMode.BLEND_ADDITIVE;
    void Draw(in VFXRenderContext ctx);
}

public sealed record VFXPresetDef(
    float Lifetime,
    float StartRadiusPct,
    float EndRadiusPct,
    Color PrimaryColor,
    Color SecondaryColor,
    IVFXRenderer Renderer);
