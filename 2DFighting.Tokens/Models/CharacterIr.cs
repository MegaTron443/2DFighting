using System;
using System.Collections.Generic;

namespace TwoDFighting.Tokens;

public sealed class CharacterIr
{
    public string Name { get; set; } = "Fighter";
    public string Description { get; set; } = "";
    public Dictionary<string, double> Constants { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, SfxDef> SfxBank { get; set; } = new(StringComparer.Ordinal);
    public List<RawLuaBlock> PreludeBlocks { get; set; } = new();
    public PhysicsIr Physics { get; set; } = new();
    public RenderingIr Rendering { get; set; } = new();
    public Dictionary<string, AnimationClipIr> Animations { get; set; } = new(StringComparer.Ordinal);
    public List<ActionBlock> OnPassive { get; set; } = new();
    public Dictionary<string, SkillIr> Skills { get; set; } = new(StringComparer.Ordinal);
}

public sealed class SfxDef
{
    public string Sound { get; set; } = "";
    public double Pitch { get; set; } = 1.0;
    public double Volume { get; set; } = 0.85;
    public double? PitchJitter { get; set; }
    public double? VolumeJitter { get; set; }
    public double? DuckWorld { get; set; }
    public int? DuckFrames { get; set; }
    public double? DuckRecovery { get; set; }
}

public sealed class PhysicsIr
{
    public double WidthPct { get; set; } = 0.05;
    public double HeightPct { get; set; } = 0.20;
    public double WalkSpeedPct { get; set; } = 0.25;
    public double JumpForcePct { get; set; } = -0.65;
    public double GravityPct { get; set; } = 1.40;
    public double Friction { get; set; } = 0.85;
}

public sealed record RgbColorIr(int R, int G, int B);

public sealed class RenderingIr
{
    public string? SpriteSheet { get; set; }
    public int FrameWidth { get; set; } = 128;
    public int FrameHeight { get; set; } = 128;
    public double DrawOffsetXPct { get; set; }
    public double DrawOffsetYPct { get; set; }
    public RgbColorIr? BodyColor { get; set; }
    public string? BodyColorExpr { get; set; }
    public string? Shader { get; set; }
    public Dictionary<string, PartIr> Parts { get; set; } = new(StringComparer.Ordinal);
}

public sealed class PartIr
{
    public string Name { get; set; } = "";
    public string? SpriteSheet { get; set; }
    public string? Shader { get; set; }
    public int ZOrder { get; set; }
    public bool Visible { get; set; } = true;
    public double OffsetXPct { get; set; }
    public double OffsetYPct { get; set; }
    public double WidthPct { get; set; } = 1.0;
    public double HeightPct { get; set; } = 1.0;
    public double RotationDeg { get; set; }
    public bool IsSocket { get; set; }
    public bool Additive { get; set; }
    public bool PortalMode { get; set; }
    public bool IsAtlas { get; set; }
    public RgbColorIr? Color { get; set; }
    public string? ColorExpr { get; set; }
    public RgbColorIr? SecondaryColor { get; set; }
    public string? SecondaryColorExpr { get; set; }
    public RgbColorIr? GlowColor { get; set; }
    public string? GlowColorExpr { get; set; }
}

public sealed class AnimationClipIr
{
    public string Name { get; set; } = "";
    public int? StartFrame { get; set; }
    public int? FrameCount { get; set; }
    public double? Speed { get; set; }
    public List<KeyframeIr> Keyframes { get; set; } = new();
}

public sealed class KeyframeIr
{
    public int AtlasFrame { get; set; }
    public int HoldTicks { get; set; } = 4;
    public bool SpawnAfterimage { get; set; }
    public double WeaponOffsetX { get; set; }
    public double WeaponOffsetY { get; set; }
    public double WeaponAngleDeg { get; set; }
}

public sealed class SkillIr
{
    public string Name { get; set; } = "";
    public string InputTrigger { get; set; } = "";
    public string Animation { get; set; } = "";
    public int Damage { get; set; } = 10;
    public string AttackHeight { get; set; } = "mid";
    public int StartupFrames { get; set; }
    public int ActiveFrames { get; set; }
    public int RecoveryFrames { get; set; }
    public bool IsHyperFrames { get; set; }
    public int HyperStartFrame { get; set; }
    public int HyperFrames { get; set; }
    public HitboxIr? Hitbox { get; set; }
    public double HitStun { get; set; } = 0.25;
    public double CooldownTime { get; set; }
    public bool IsBlockBreak { get; set; }
    public bool IsCounter { get; set; }
    public bool IsCustomLogic { get; set; }
    public List<ActionBlock> OnCustomLogic { get; set; } = new();
    public List<ActionBlock> OnHit { get; set; } = new();
    public List<ActionBlock> OnCounter { get; set; } = new();
    public List<ActionBlock> OnBlockBreak { get; set; } = new();
}

public sealed class HitboxIr
{
    public double XOffsetPct { get; set; }
    public double YOffsetPct { get; set; }
    public double WidthPct { get; set; } = 0.2;
    public double HeightPct { get; set; } = 0.2;
}
