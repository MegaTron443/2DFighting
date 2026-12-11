using System;
using System.Collections.Generic;
using System.Linq;

namespace TwoDFighting.Tokens;

public enum CallbackContext
{
    OnPassive,
    OnCustomLogic,
    OnHit,
    OnCounter,
    OnBlockBreak,
    ProjectileTrajectory,
    ProjectileOnHit
}

public readonly record struct ConnectionCheckResult(bool Allowed, string Reason);

public static class BlockConnectionRules
{
    public const int MaxControlNestingDepth = 6;

    public static bool CanContainChildren(BlockType type) => type is
        BlockType.OnFrameEquals or
        BlockType.OnFrameRange or
        BlockType.IfCondition or
        BlockType.ForLoop or
        BlockType.SpawnProjectile;

    public static CallbackContext ResolveChildContext(CallbackContext parentContext, BlockType parentType, string? containerSlot = null)
    {
        if (parentType == BlockType.SpawnProjectile)
        {
            return string.Equals(containerSlot, "Trajectory", StringComparison.OrdinalIgnoreCase)
                ? CallbackContext.ProjectileTrajectory
                : CallbackContext.ProjectileOnHit;
        }
        return parentContext;
    }

    public static ConnectionCheckResult CanConnect(
        CallbackContext context,
        BlockType? parentType,
        BlockType childType,
        string? containerSlot = null,
        int nestingDepth = 0)
    {
        if (parentType.HasValue && !CanContainChildren(parentType.Value))
        {
            return new ConnectionCheckResult(false, $"{parentType.Value} is a leaf block and cannot contain child blocks.");
        }

        CallbackContext effectiveContext = parentType.HasValue
            ? ResolveChildContext(context, parentType.Value, containerSlot)
            : context;

        bool childIsControlContainer = childType is BlockType.OnFrameEquals or BlockType.OnFrameRange or BlockType.IfCondition or BlockType.ForLoop;
        if (childIsControlContainer && nestingDepth > MaxControlNestingDepth)
        {
            return new ConnectionCheckResult(false, $"Control flow nesting cannot exceed {MaxControlNestingDepth} levels.");
        }

        if (parentType == BlockType.OnFrameEquals && childType == BlockType.OnFrameEquals)
        {
            return new ConnectionCheckResult(false, "Cannot nest OnFrameEquals directly inside another OnFrameEquals block (mutually exclusive frame equality).");
        }

        if (childType is BlockType.OnFrameEquals or BlockType.OnFrameRange && effectiveContext != CallbackContext.OnCustomLogic)
        {
            return new ConnectionCheckResult(false, $"{childType} requires 'character.CurrentActionFrame' and is only valid inside OnCustomLogic.");
        }

        if (childType is BlockType.ApplyHitForce or BlockType.ApplyLaunchForce &&
            effectiveContext is CallbackContext.OnPassive or CallbackContext.ProjectileTrajectory)
        {
            return new ConnectionCheckResult(false, $"{childType} requires a hit target and cannot run in {effectiveContext}.");
        }

        if (childType == BlockType.SetHitbox &&
            effectiveContext is CallbackContext.OnPassive or CallbackContext.ProjectileTrajectory or CallbackContext.ProjectileOnHit)
        {
            return new ConnectionCheckResult(false, $"SetHitbox requires an active 'skill' parameter and cannot run in {effectiveContext}.");
        }

        if (effectiveContext == CallbackContext.ProjectileTrajectory &&
            childType is BlockType.LerpPartWindow or BlockType.SetPartOffset or BlockType.SetPartVisible or BlockType.SetShaderUniform or BlockType.SpawnAfterimage)
        {
            return new ConnectionCheckResult(false, $"{childType} targets character rig parts and cannot run inside ProjectileTrajectory.");
        }

        if (effectiveContext == CallbackContext.ProjectileTrajectory && childType == BlockType.SpawnProjectile)
        {
            return new ConnectionCheckResult(false, "Cannot recursively SpawnProjectile inside another projectile's per-tick Trajectory callback.");
        }

        return new ConnectionCheckResult(true, "OK");
    }

    public static IReadOnlyList<BlockType> GetAllowedChildBlocks(
        CallbackContext context,
        BlockType? parentType,
        string? containerSlot = null,
        int nestingDepth = 0)
    {
        var allowed = new List<BlockType>();
        foreach (BlockType candidate in Enum.GetValues<BlockType>())
        {
            if (CanConnect(context, parentType, candidate, containerSlot, nestingDepth).Allowed)
            {
                allowed.Add(candidate);
            }
        }
        return allowed;
    }

    public static List<string> ValidateTree(CharacterIr ir)
    {
        ArgumentNullException.ThrowIfNull(ir);
        var errors = new List<string>();

        ValidateBlockList(ir.OnPassive, CallbackContext.OnPassive, parentType: null, containerSlot: null, depth: 0, errors, "OnPassive");

        foreach (string key in ir.Skills.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            SkillIr sk = ir.Skills[key];
            ValidateBlockList(sk.OnCustomLogic, CallbackContext.OnCustomLogic, null, null, 0, errors, $"Skills.{key}.OnCustomLogic");
            ValidateBlockList(sk.OnHit, CallbackContext.OnHit, null, null, 0, errors, $"Skills.{key}.OnHit");
            ValidateBlockList(sk.OnCounter, CallbackContext.OnCounter, null, null, 0, errors, $"Skills.{key}.OnCounter");
            ValidateBlockList(sk.OnBlockBreak, CallbackContext.OnBlockBreak, null, null, 0, errors, $"Skills.{key}.OnBlockBreak");
        }

        return errors;
    }

    private static void ValidateBlockList(
        List<ActionBlock> blocks,
        CallbackContext context,
        BlockType? parentType,
        string? containerSlot,
        int depth,
        List<string> errors,
        string path)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            ActionBlock b = blocks[i];
            ConnectionCheckResult check = CanConnect(context, parentType, b.Type, containerSlot, depth);
            if (!check.Allowed)
            {
                errors.Add($"{path}[{i}] ({b.Type}): {check.Reason}");
            }

            CallbackContext childCtx = parentType.HasValue
                ? ResolveChildContext(context, parentType.Value, containerSlot)
                : context;

            switch (b)
            {
                case OnFrameEqualsBlock eq:
                    ValidateBlockList(eq.Body, childCtx, BlockType.OnFrameEquals, "Body", depth + 1, errors, $"{path}[{i}]");
                    break;
                case OnFrameRangeBlock rng:
                    ValidateBlockList(rng.Body, childCtx, BlockType.OnFrameRange, "Body", depth + 1, errors, $"{path}[{i}]");
                    break;
                case IfConditionBlock ifb:
                    ValidateBlockList(ifb.ThenBody, childCtx, BlockType.IfCondition, "Then", depth + 1, errors, $"{path}[{i}].Then");
                    for (int br = 0; br < ifb.ElseIfBranches.Count; br++)
                    {
                        ValidateBlockList(ifb.ElseIfBranches[br].Body, childCtx, BlockType.IfCondition, $"ElseIf{br}", depth + 1, errors, $"{path}[{i}].ElseIf[{br}]");
                    }
                    ValidateBlockList(ifb.ElseBody, childCtx, BlockType.IfCondition, "Else", depth + 1, errors, $"{path}[{i}].Else");
                    break;
                case ForLoopBlock fl:
                    ValidateBlockList(fl.Body, childCtx, BlockType.ForLoop, "Body", depth + 1, errors, $"{path}[{i}]");
                    break;
                case SpawnProjectileBlock sp:
                    ValidateBlockList(sp.Trajectory, childCtx, BlockType.SpawnProjectile, "Trajectory", depth + 1, errors, $"{path}[{i}].Trajectory");
                    ValidateBlockList(sp.OnHit, childCtx, BlockType.SpawnProjectile, "OnHit", depth + 1, errors, $"{path}[{i}].OnHit");
                    break;
            }
        }
    }

    public static ActionBlock CreateDefaultBlock(BlockType type, CallbackContext context, CharacterIr? ir = null)
    {
        string firstPart = ir != null && ir.Rendering.Parts.Count > 0
            ? ir.Rendering.Parts.Keys.OrderBy(k => k, StringComparer.Ordinal).First()
            : "body";
        string firstSfx = ir != null && ir.SfxBank.Count > 0
            ? ir.SfxBank.Keys.OrderBy(k => k, StringComparer.Ordinal).First()
            : "hit";
        string physicsTarget = context == CallbackContext.ProjectileTrajectory ? "proj" : "player";

        return type switch
        {
            BlockType.OnFrameEquals => new OnFrameEqualsBlock { Frame = 1, FrameVar = "f" },
            BlockType.OnFrameRange => new OnFrameRangeBlock { StartFrame = 1, EndFrame = 6, FrameVar = "f" },
            BlockType.IfCondition => new IfConditionBlock { Condition = "player.IsGrounded" },
            BlockType.ForLoop => new ForLoopBlock { IteratorVar = "i", StartExpr = "1", EndExpr = "3" },
            BlockType.LerpPartWindow => new LerpPartWindowBlock
            {
                Target = "character",
                PartName = firstPart,
                X0 = "0",
                Y0 = "0",
                R0 = "0",
                X1 = "0.15",
                Y1 = "-0.05",
                R1 = "25",
                TExpr = "f / 6.0"
            },
            BlockType.SetPartOffset => new SetPartOffsetBlock { Target = "character", PartName = firstPart, X = "0", Y = "0", Rotation = "0" },
            BlockType.SetPartVisible => new SetPartVisibleBlock { Target = "character", PartName = firstPart, VisibleExpr = "true" },
            BlockType.SetShaderUniform => new SetShaderUniformBlock
            {
                Target = "character",
                Method = "SetShaderFloat",
                UniformName = "u_AccentMix",
                Values = new List<string> { "1.0" }
            },
            BlockType.SpawnAfterimage => new SpawnAfterimageBlock { Target = "character", Args = new List<string> { "255", "120", "200" } },
            BlockType.SetVelocity => new SetVelocityBlock { Target = physicsTarget, Vx = "240", Vy = "0" },
            BlockType.Translate => new TranslateBlock { Target = physicsTarget, Dx = "12", Dy = "0" },
            BlockType.TeleportClean => new TeleportCleanBlock { Target = physicsTarget, X = "player.PosX + 120", Y = "player.PosY", ZeroVelocity = true },
            BlockType.SetCustomData => new SetCustomDataBlock { Target = "character", Key = "state_flag", ValueExpr = "1" },
            BlockType.ApplyHitForce => new ApplyHitForceBlock { Attacker = "player", Defender = "target", Damage = "10", HitStun = "0.28", KnockbackPct = "0.18" },
            BlockType.ApplyLaunchForce => new ApplyLaunchForceBlock { Attacker = "player", Defender = "target", Damage = "14", HitStun = "0.42", HorizontalPct = "0.15", VerticalPct = "-0.50" },
            BlockType.SetHitbox => new SetHitboxBlock { SkillExpr = "skill", XOffsetPct = "0.08", YOffsetPct = "-0.02", WidthPct = "0.16", HeightPct = "0.12" },
            BlockType.SetHitstop => new SetHitstopBlock { Frames = "4" },
            BlockType.SpawnProjectile => new SpawnProjectileBlock
            {
                Owner = "player",
                ConfigFields = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["damage"] = "8",
                    ["height_pct"] = "0.06",
                    ["hitStun"] = "0.28",
                    ["lifetime"] = "0.75",
                    ["speed_x_pct"] = "0.7",
                    ["width_pct"] = "0.06",
                    ["x_offset_pct"] = "0.07",
                    ["y_offset_pct"] = "-0.02"
                }
            },
            BlockType.SpawnVFX => new SpawnVFXBlock
            {
                Owner = "player",
                ConfigFields = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["preset"] = "\"Shockwave\"",
                    ["scale"] = "1.0"
                }
            },
            BlockType.PlaySkillSfx => new PlaySkillSfxBlock
            {
                Owner = "player",
                SfxKey = firstSfx,
                IsRawExpression = ir == null || !ir.SfxBank.ContainsKey(firstSfx) ? false : false
            },
            BlockType.CameraOrPostFX => new CameraOrPostFXBlock
            {
                FunctionName = "TriggerScreenShake",
                Args = new List<string> { "4", "8", "6" }
            },
            BlockType.RawLuaBlock => new RawLuaBlock { Source = "-- custom Lua" },
            _ => new RawLuaBlock { Source = "-- custom Lua" }
        };
    }
}
