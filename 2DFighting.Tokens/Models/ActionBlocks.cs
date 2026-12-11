using System;
using System.Collections.Generic;

namespace TwoDFighting.Tokens;

public abstract class ActionBlock
{
    public string Id { get; set; } = string.Empty;
    public abstract BlockType Type { get; }
}

public sealed class OnFrameEqualsBlock : ActionBlock
{
    public override BlockType Type => BlockType.OnFrameEquals;
    public int Frame { get; set; }
    public string FrameVar { get; set; } = "f";
    public List<ActionBlock> Body { get; set; } = new();
}

public sealed class OnFrameRangeBlock : ActionBlock
{
    public override BlockType Type => BlockType.OnFrameRange;
    public int? StartFrame { get; set; }
    public int? EndFrame { get; set; }
    public bool StartExclusive { get; set; }
    public string FrameVar { get; set; } = "f";
    public List<ActionBlock> Body { get; set; } = new();
}

public sealed record ElseIfBranch(string Condition, List<ActionBlock> Body);

public sealed class IfConditionBlock : ActionBlock
{
    public override BlockType Type => BlockType.IfCondition;
    public string Condition { get; set; } = "true";
    public List<ActionBlock> ThenBody { get; set; } = new();
    public List<ElseIfBranch> ElseIfBranches { get; set; } = new();
    public List<ActionBlock> ElseBody { get; set; } = new();
}

public sealed class ForLoopBlock : ActionBlock
{
    public override BlockType Type => BlockType.ForLoop;
    public string IteratorVar { get; set; } = "i";
    public string StartExpr { get; set; } = "1";
    public string EndExpr { get; set; } = "1";
    public string? StepExpr { get; set; }
    public List<ActionBlock> Body { get; set; } = new();
}

public sealed class LerpPartWindowBlock : ActionBlock
{
    public override BlockType Type => BlockType.LerpPartWindow;
    public string Target { get; set; } = "character";
    public string PartName { get; set; } = "";
    public string X0 { get; set; } = "0";
    public string Y0 { get; set; } = "0";
    public string R0 { get; set; } = "0";
    public string X1 { get; set; } = "0";
    public string Y1 { get; set; } = "0";
    public string R1 { get; set; } = "0";
    public string TExpr { get; set; } = "1";
}

public sealed class SetPartOffsetBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetPartOffset;
    public string Target { get; set; } = "character";
    public string PartName { get; set; } = "";
    public string X { get; set; } = "0";
    public string Y { get; set; } = "0";
    public string Rotation { get; set; } = "0";
}

public sealed class SetPartVisibleBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetPartVisible;
    public string Target { get; set; } = "character";
    public string PartName { get; set; } = "";
    public string VisibleExpr { get; set; } = "true";
}

public sealed class SetShaderUniformBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetShaderUniform;
    public string Target { get; set; } = "character";
    public string Method { get; set; } = "SetShaderFloat";
    public string? PartName { get; set; }
    public string UniformName { get; set; } = "";
    public List<string> Values { get; set; } = new();
}

public sealed class SpawnAfterimageBlock : ActionBlock
{
    public override BlockType Type => BlockType.SpawnAfterimage;
    public string Target { get; set; } = "character";
    public List<string> Args { get; set; } = new();
}

public sealed class SetVelocityBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetVelocity;
    public string Target { get; set; } = "player";
    public string Vx { get; set; } = "0";
    public string Vy { get; set; } = "0";
}

public sealed class TranslateBlock : ActionBlock
{
    public override BlockType Type => BlockType.Translate;
    public string Target { get; set; } = "player";
    public string Dx { get; set; } = "0";
    public string Dy { get; set; } = "0";
}

public sealed class TeleportCleanBlock : ActionBlock
{
    public override BlockType Type => BlockType.TeleportClean;
    public string Target { get; set; } = "player";
    public string X { get; set; } = "0";
    public string Y { get; set; } = "0";
    public bool ZeroVelocity { get; set; }
}

public sealed class SetCustomDataBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetCustomData;
    public string Target { get; set; } = "character";
    public string Key { get; set; } = "";
    public string ValueExpr { get; set; } = "0";
}

public sealed class ApplyHitForceBlock : ActionBlock
{
    public override BlockType Type => BlockType.ApplyHitForce;
    public string Attacker { get; set; } = "player";
    public string Defender { get; set; } = "target";
    public string Damage { get; set; } = "0";
    public string HitStun { get; set; } = "0.25";
    public string KnockbackPct { get; set; } = "0";
    public string? VerticalBoostPct { get; set; }
}

public sealed class ApplyLaunchForceBlock : ActionBlock
{
    public override BlockType Type => BlockType.ApplyLaunchForce;
    public string Attacker { get; set; } = "player";
    public string Defender { get; set; } = "target";
    public string Damage { get; set; } = "0";
    public string HitStun { get; set; } = "0.25";
    public string HorizontalPct { get; set; } = "0";
    public string VerticalPct { get; set; } = "0";
}

public sealed class SetHitboxBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetHitbox;
    public string SkillExpr { get; set; } = "skill";
    public string XOffsetPct { get; set; } = "0";
    public string YOffsetPct { get; set; } = "0";
    public string WidthPct { get; set; } = "0.2";
    public string HeightPct { get; set; } = "0.2";
}

public sealed class SetHitstopBlock : ActionBlock
{
    public override BlockType Type => BlockType.SetHitstop;
    public string Frames { get; set; } = "0";
}

public sealed class SpawnProjectileBlock : ActionBlock
{
    public override BlockType Type => BlockType.SpawnProjectile;
    public string Owner { get; set; } = "player";
    public string? AssignToVar { get; set; }
    public bool IsLocalAssign { get; set; }
    public Dictionary<string, string> ConfigFields { get; set; } = new(StringComparer.Ordinal);
    public string? TrajectoryPresetExpr { get; set; }
    public string TrajectoryProjParam { get; set; } = "proj";
    public string TrajectoryDtParam { get; set; } = "dt";
    public List<ActionBlock> Trajectory { get; set; } = new();
    public List<ActionBlock> OnHit { get; set; } = new();
    public string OnHitProjParam { get; set; } = "proj";
}

public sealed class SpawnVFXBlock : ActionBlock
{
    public override BlockType Type => BlockType.SpawnVFX;
    public string Owner { get; set; } = "player";
    public Dictionary<string, string> ConfigFields { get; set; } = new(StringComparer.Ordinal);
}

public sealed class PlaySkillSfxBlock : ActionBlock
{
    public override BlockType Type => BlockType.PlaySkillSfx;
    public string Owner { get; set; } = "player";
    public string SfxKey { get; set; } = "";
    public bool IsRawExpression { get; set; }
    public Dictionary<string, string> Overrides { get; set; } = new(StringComparer.Ordinal);
}

public sealed class CameraOrPostFXBlock : ActionBlock
{
    public override BlockType Type => BlockType.CameraOrPostFX;
    public string FunctionName { get; set; } = "";
    public List<string> Args { get; set; } = new();
}

public sealed class RawLuaBlock : ActionBlock
{
    public override BlockType Type => BlockType.RawLuaBlock;
    public string Source { get; set; } = "";
    public int StartLine { get; set; }
    public int EndLine { get; set; }
}
