using System;
using System.Collections.Generic;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.Services;

public enum SkillPhase
{
    Idle,
    Startup,
    Active,
    Recovery
}

public sealed class PreviewPartState
{
    public string Name { get; set; } = "";
    public string? SpriteSheet { get; set; }
    public int ZOrder { get; set; }
    public bool Visible { get; set; } = true;
    public bool IsSocket { get; set; }
    public double OffsetXPct { get; set; }
    public double OffsetYPct { get; set; }
    public double SocketOffsetXPct { get; set; }
    public double SocketOffsetYPct { get; set; }
    public double WidthPct { get; set; } = 1.0;
    public double HeightPct { get; set; } = 1.0;
    public double RotationDeg { get; set; }
    public double SocketAngleDeg { get; set; }
    public RgbColorIr Color { get; set; } = new(160, 200, 255);
}

public sealed record PreviewProjectileState(
    double XOffsetPct,
    double YOffsetPct,
    double WidthPct,
    double HeightPct,
    string? SpriteSheet = null);

public sealed record PreviewVfxState(
    string Preset,
    double XOffsetPct,
    double YOffsetPct,
    double Scale);

public sealed record PreviewTeleportState(
    double PosX,
    double PosY,
    bool ZeroVelocity);

public sealed class PreviewFrameState
{
    public int Frame { get; set; }
    public int TotalFrames { get; set; }
    public bool FacingRight { get; set; } = true;
    public SkillPhase Phase { get; set; } = SkillPhase.Idle;
    public bool IsHitboxActive { get; set; }
    public HitboxIr? ActiveHitbox { get; set; }
    public PhysicsIr Hurtbox { get; set; } = new();
    public double DrawOffsetXPct { get; set; }
    public double DrawOffsetYPct { get; set; }
    public string? BaseSpriteSheet { get; set; }
    public int FrameWidth { get; set; } = 128;
    public int FrameHeight { get; set; } = 128;
    public int AtlasFrame { get; set; }
    public List<PreviewPartState> Parts { get; set; } = new();
    public List<PreviewProjectileState> Projectiles { get; set; } = new();
    public List<PreviewVfxState> VfxMarkers { get; set; } = new();
    public PreviewTeleportState? TeleportTarget { get; set; }
}

/// <summary>
/// Evaluates a character's visual parts, socket animation keyframes, hitbox, projectiles, and VFX at a fixed tick.
/// Coordinate space matches <c>2DFighting.Engine</c> (1920x1080 logical world, GroundY = 918).
/// </summary>
public static class SkillPreviewEvaluator
{
    public const double LogicalWidth = 1920.0;
    public const double LogicalHeight = 1080.0;
    public const double GroundY = 918.0;
    public const double DefaultAnchorX = 960.0;
    public const double DefaultAnchorY = 810.0;

    public static PreviewFrameState Evaluate(CharacterIr ir, SkillIr? skill, int frame, bool facingRight = true)
    {
        ArgumentNullException.ThrowIfNull(ir);

        var partMap = new Dictionary<string, PreviewPartState>(StringComparer.Ordinal);
        foreach (var kv in ir.Rendering.Parts)
        {
            PartIr p = kv.Value;
            partMap[kv.Key] = new PreviewPartState
            {
                Name = p.Name,
                SpriteSheet = p.SpriteSheet ?? ir.Rendering.SpriteSheet,
                ZOrder = p.ZOrder,
                Visible = p.Visible,
                IsSocket = p.IsSocket,
                OffsetXPct = p.OffsetXPct,
                OffsetYPct = p.OffsetYPct,
                WidthPct = p.WidthPct,
                HeightPct = p.HeightPct,
                RotationDeg = p.RotationDeg,
                Color = p.Color ?? ir.Rendering.BodyColor ?? new RgbColorIr(120, 175, 255)
            };
        }

        var state = new PreviewFrameState
        {
            Frame = Math.Max(0, frame),
            FacingRight = facingRight,
            DrawOffsetXPct = ir.Rendering.DrawOffsetXPct,
            DrawOffsetYPct = ir.Rendering.DrawOffsetYPct,
            BaseSpriteSheet = ir.Rendering.SpriteSheet,
            FrameWidth = Math.Max(1, ir.Rendering.FrameWidth),
            FrameHeight = Math.Max(1, ir.Rendering.FrameHeight),
            Hurtbox = new PhysicsIr
            {
                WidthPct = ir.Physics.WidthPct,
                HeightPct = ir.Physics.HeightPct,
                WalkSpeedPct = ir.Physics.WalkSpeedPct,
                JumpForcePct = ir.Physics.JumpForcePct,
                GravityPct = ir.Physics.GravityPct,
                Friction = ir.Physics.Friction
            }
        };

        if (skill != null)
        {
            int total = Math.Max(1, skill.StartupFrames + skill.ActiveFrames + skill.RecoveryFrames);
            state.TotalFrames = total;

            if (frame < skill.StartupFrames)
                state.Phase = SkillPhase.Startup;
            else if (frame < skill.StartupFrames + skill.ActiveFrames)
                state.Phase = SkillPhase.Active;
            else
                state.Phase = SkillPhase.Recovery;

            state.IsHitboxActive = frame >= skill.StartupFrames && frame < (skill.StartupFrames + skill.ActiveFrames);
            if (skill.Hitbox != null)
            {
                state.ActiveHitbox = new HitboxIr
                {
                    XOffsetPct = skill.Hitbox.XOffsetPct,
                    YOffsetPct = skill.Hitbox.YOffsetPct,
                    WidthPct = skill.Hitbox.WidthPct,
                    HeightPct = skill.Hitbox.HeightPct
                };
            }

            ApplyClipFrameAndSockets(ir, skill.Animation, frame, partMap, state);

            var env = BuildVars(ir, frame, facingRight);
            EvaluateBlockList(skill.OnCustomLogic, frame, facingRight, env, partMap, state);
        }

        var ordered = new List<PreviewPartState>(partMap.Values);
        ordered.Sort((a, b) =>
        {
            int cmp = a.ZOrder.CompareTo(b.ZOrder);
            return cmp != 0 ? cmp : string.Compare(a.Name, b.Name, StringComparison.Ordinal);
        });
        state.Parts = ordered;
        return state;
    }

    public static double TryEval(string? expr, IReadOnlyDictionary<string, double> vars, double fallback) =>
        PreviewExpressionEvaluator.TryEvalNumber(expr, vars, fallback, facingRight: true);

    private static void ApplyClipFrameAndSockets(
        CharacterIr ir,
        string clipName,
        int frame,
        Dictionary<string, PreviewPartState> partMap,
        PreviewFrameState state)
    {
        if (string.IsNullOrEmpty(clipName) || !ir.Animations.TryGetValue(clipName, out AnimationClipIr? clip))
            return;

        if (clip.Keyframes.Count > 0)
        {
            int totalHold = 0;
            foreach (KeyframeIr k in clip.Keyframes)
                totalHold += Math.Max(1, k.HoldTicks);

            int wrapped = totalHold > 0 ? Math.Max(0, frame) % totalHold : 0;
            int acc = 0;
            KeyframeIr active = clip.Keyframes[0];
            foreach (KeyframeIr k in clip.Keyframes)
            {
                acc += Math.Max(1, k.HoldTicks);
                if (wrapped < acc)
                {
                    active = k;
                    break;
                }
            }

            state.AtlasFrame = active.AtlasFrame;
            foreach (PreviewPartState part in partMap.Values)
            {
                if (!part.IsSocket) continue;
                part.SocketOffsetXPct = active.WeaponOffsetX;
                part.SocketOffsetYPct = active.WeaponOffsetY;
                part.SocketAngleDeg = active.WeaponAngleDeg;
            }
        }
        else if ((clip.FrameCount ?? 0) > 0)
        {
            double speed = clip.Speed ?? 8.0;
            int idx = (int)Math.Floor((Math.Max(0, frame) / 60.0) * speed) % Math.Max(1, clip.FrameCount!.Value);
            state.AtlasFrame = (clip.StartFrame ?? 0) + idx;
        }
    }

    private static Dictionary<string, double> BuildVars(CharacterIr ir, int frame, bool facingRight)
    {
        double charW = LogicalWidth * ir.Physics.WidthPct;
        double charH = LogicalHeight * ir.Physics.HeightPct;
        double centerY = GroundY - charH * 0.5;

        var env = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in ir.Constants)
            env[kv.Key] = kv.Value;

        env["f"] = frame;
        env["dt"] = 1.0 / 60.0;
        env["dir"] = facingRight ? 1.0 : -1.0;
        env["sw"] = LogicalWidth;
        env["sh"] = LogicalHeight;
        env["PhysicsEngine.LogicalWidth"] = LogicalWidth;
        env["PhysicsEngine.LogicalHeight"] = LogicalHeight;
        env["PhysicsEngine.GroundY"] = GroundY;
        env["character.Width"] = charW;
        env["character.Height"] = charH;
        env["character.CurrentActionFrame"] = frame;
        env["player.ScreenWidth"] = LogicalWidth;
        env["player.ScreenHeight"] = LogicalHeight;
        env["player.PosX"] = DefaultAnchorX;
        env["player.PosY"] = centerY;
        env["player.IsGrounded"] = 1.0;
        env["player.FacingRight"] = facingRight ? 1.0 : 0.0;
        return env;
    }

    private static void EvaluateBlockList(
        List<ActionBlock> blocks,
        int frame,
        bool facingRight,
        Dictionary<string, double> env,
        Dictionary<string, PreviewPartState> parts,
        PreviewFrameState state)
    {
        foreach (ActionBlock b in blocks)
        {
            switch (b)
            {
                case OnFrameEqualsBlock eq:
                    if (frame == eq.Frame)
                        EvaluateBlockList(eq.Body, frame, facingRight, env, parts, state);
                    break;

                case OnFrameRangeBlock rng:
                    bool lowerOk = !rng.StartFrame.HasValue || (rng.StartExclusive ? frame > rng.StartFrame.Value : frame >= rng.StartFrame.Value);
                    bool upperOk = !rng.EndFrame.HasValue || frame <= rng.EndFrame.Value;
                    if (lowerOk && upperOk)
                        EvaluateBlockList(rng.Body, frame, facingRight, env, parts, state);
                    break;

                case IfConditionBlock ifb:
                    if (PreviewExpressionEvaluator.TryEvalCondition(ifb.Condition, env, facingRight))
                    {
                        EvaluateBlockList(ifb.ThenBody, frame, facingRight, env, parts, state);
                    }
                    else
                    {
                        bool matchedElseIf = false;
                        foreach (ElseIfBranch br in ifb.ElseIfBranches)
                        {
                            if (PreviewExpressionEvaluator.TryEvalCondition(br.Condition, env, facingRight))
                            {
                                EvaluateBlockList(br.Body, frame, facingRight, env, parts, state);
                                matchedElseIf = true;
                                break;
                            }
                        }
                        if (!matchedElseIf && ifb.ElseBody.Count > 0)
                            EvaluateBlockList(ifb.ElseBody, frame, facingRight, env, parts, state);
                    }
                    break;

                case RawLuaBlock raw:
                    PreviewExpressionEvaluator.TryApplySimpleAssignments(raw.Source, env, facingRight);
                    break;

                case LerpPartWindowBlock lp:
                    if (parts.TryGetValue(lp.PartName, out PreviewPartState? lPart))
                    {
                        double rawT = PreviewExpressionEvaluator.TryEvalNumber(lp.TExpr, env, 0.0, facingRight);
                        double clamped = Math.Clamp(rawT, 0.0, 1.0);
                        double s = clamped * clamped * (3.0 - 2.0 * clamped);
                        double x0 = PreviewExpressionEvaluator.TryEvalNumber(lp.X0, env, lPart.OffsetXPct, facingRight);
                        double y0 = PreviewExpressionEvaluator.TryEvalNumber(lp.Y0, env, lPart.OffsetYPct, facingRight);
                        double r0 = PreviewExpressionEvaluator.TryEvalNumber(lp.R0, env, lPart.RotationDeg, facingRight);
                        double x1 = PreviewExpressionEvaluator.TryEvalNumber(lp.X1, env, lPart.OffsetXPct, facingRight);
                        double y1 = PreviewExpressionEvaluator.TryEvalNumber(lp.Y1, env, lPart.OffsetYPct, facingRight);
                        double r1 = PreviewExpressionEvaluator.TryEvalNumber(lp.R1, env, lPart.RotationDeg, facingRight);
                        lPart.OffsetXPct = x0 + (x1 - x0) * s;
                        lPart.OffsetYPct = y0 + (y1 - y0) * s;
                        lPart.RotationDeg = r0 + (r1 - r0) * s;
                    }
                    break;

                case SetPartOffsetBlock spo:
                    if (parts.TryGetValue(spo.PartName, out PreviewPartState? oPart))
                    {
                        oPart.OffsetXPct = PreviewExpressionEvaluator.TryEvalNumber(spo.X, env, oPart.OffsetXPct, facingRight);
                        oPart.OffsetYPct = PreviewExpressionEvaluator.TryEvalNumber(spo.Y, env, oPart.OffsetYPct, facingRight);
                        oPart.RotationDeg = PreviewExpressionEvaluator.TryEvalNumber(spo.Rotation, env, oPart.RotationDeg, facingRight);
                    }
                    break;

                case SetPartVisibleBlock spv:
                    if (parts.TryGetValue(spv.PartName, out PreviewPartState? vPart))
                    {
                        string vis = spv.VisibleExpr.Trim();
                        if (string.Equals(vis, "true", StringComparison.OrdinalIgnoreCase)) vPart.Visible = true;
                        else if (string.Equals(vis, "false", StringComparison.OrdinalIgnoreCase)) vPart.Visible = false;
                    }
                    break;

                case SetHitboxBlock shb:
                    state.ActiveHitbox = new HitboxIr
                    {
                        XOffsetPct = PreviewExpressionEvaluator.TryEvalNumber(shb.XOffsetPct, env, 0.0, facingRight),
                        YOffsetPct = PreviewExpressionEvaluator.TryEvalNumber(shb.YOffsetPct, env, 0.0, facingRight),
                        WidthPct = PreviewExpressionEvaluator.TryEvalNumber(shb.WidthPct, env, 0.2, facingRight),
                        HeightPct = PreviewExpressionEvaluator.TryEvalNumber(shb.HeightPct, env, 0.2, facingRight)
                    };
                    state.IsHitboxActive = true;
                    break;

                case TeleportCleanBlock tc:
                    state.TeleportTarget = new PreviewTeleportState(
                        PreviewExpressionEvaluator.TryEvalNumber(tc.X, env, DefaultAnchorX, facingRight),
                        PreviewExpressionEvaluator.TryEvalNumber(tc.Y, env, DefaultAnchorY, facingRight),
                        tc.ZeroVelocity);
                    break;

                case SpawnProjectileBlock sp:
                    string? pSprite = null;
                    if (sp.ConfigFields.TryGetValue("sprite_sheet", out string? sRaw) || sp.ConfigFields.TryGetValue("sprite", out sRaw))
                        pSprite = sRaw.Trim('"', '\'', ' ');
                    state.Projectiles.Add(new PreviewProjectileState(
                        sp.ConfigFields.TryGetValue("x_offset_pct", out string? xRaw) ? PreviewExpressionEvaluator.TryEvalNumber(xRaw, env, 0.06, facingRight) : 0.06,
                        sp.ConfigFields.TryGetValue("y_offset_pct", out string? yRaw) ? PreviewExpressionEvaluator.TryEvalNumber(yRaw, env, 0.0, facingRight) : 0.0,
                        sp.ConfigFields.TryGetValue("width_pct", out string? wRaw) ? PreviewExpressionEvaluator.TryEvalNumber(wRaw, env, 0.035, facingRight) : 0.035,
                        sp.ConfigFields.TryGetValue("height_pct", out string? hRaw) ? PreviewExpressionEvaluator.TryEvalNumber(hRaw, env, 0.055, facingRight) : 0.055,
                        pSprite));
                    break;

                case SpawnVFXBlock vfx:
                    string preset = vfx.ConfigFields.TryGetValue("preset", out string? pRaw) ? pRaw.Trim('"', '\'') : "VFX";
                    double vx = vfx.ConfigFields.TryGetValue("x_offset_pct", out string? vxRaw) ? PreviewExpressionEvaluator.TryEvalNumber(vxRaw, env, 0.0, facingRight) : 0.0;
                    double vy = vfx.ConfigFields.TryGetValue("y_offset_pct", out string? vyRaw) ? PreviewExpressionEvaluator.TryEvalNumber(vyRaw, env, 0.0, facingRight) : 0.0;
                    double scale = vfx.ConfigFields.TryGetValue("scale", out string? scRaw) ? PreviewExpressionEvaluator.TryEvalNumber(scRaw, env, 1.0, facingRight) : 1.0;
                    state.VfxMarkers.Add(new PreviewVfxState(preset, vx, vy, scale));
                    break;
            }
        }
    }
}
