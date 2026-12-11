using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TwoDFighting.Tokens;

public sealed class IrToLuaEmitter
{
    public string Emit(CharacterIr ir)
    {
        ArgumentNullException.ThrowIfNull(ir);

        var sb = new StringBuilder(8192);

        if (ir.Constants.Count > 0)
        {
            foreach (string key in SortedKeys(ir.Constants.Keys))
            {
                sb.Append("local ").Append(key).Append(" = ").Append(FormatNumber(ir.Constants[key])).Append('\n');
            }
            sb.Append('\n');
        }

        if (ir.SfxBank.Count > 0)
        {
            sb.Append("local SFX = {\n");
            foreach (string key in SortedKeys(ir.SfxBank.Keys))
            {
                SfxDef sfx = ir.SfxBank[key];
                sb.Append("    ").Append(key).Append(" = { ");
                sb.Append("sound = ").Append(LuaTokenCursor.FormatLuaStringLiteral(sfx.Sound));
                sb.Append(", pitch = ").Append(FormatNumber(sfx.Pitch));
                sb.Append(", volume = ").Append(FormatNumber(sfx.Volume));
                if (sfx.PitchJitter.HasValue)
                    sb.Append(", pitch_jitter = ").Append(FormatNumber(sfx.PitchJitter.Value));
                if (sfx.VolumeJitter.HasValue)
                    sb.Append(", volume_jitter = ").Append(FormatNumber(sfx.VolumeJitter.Value));
                if (sfx.DuckWorld.HasValue)
                    sb.Append(", duck_world = ").Append(FormatNumber(sfx.DuckWorld.Value));
                if (sfx.DuckFrames.HasValue)
                    sb.Append(", duck_frames = ").Append(sfx.DuckFrames.Value.ToString(CultureInfo.InvariantCulture));
                if (sfx.DuckRecovery.HasValue)
                    sb.Append(", duck_recovery = ").Append(FormatNumber(sfx.DuckRecovery.Value));
                sb.Append(" },\n");
            }
            sb.Append("}\n\n");
        }

        foreach (RawLuaBlock prelude in ir.PreludeBlocks)
        {
            EmitRawLines(sb, prelude.Source, indentLevel: 0);
            sb.Append('\n');
        }

        sb.Append("local Character = {\n");
        sb.Append("    name = ").Append(LuaTokenCursor.FormatLuaStringLiteral(ir.Name)).Append(",\n");
        sb.Append("    description = ").Append(LuaTokenCursor.FormatLuaStringLiteral(ir.Description.Replace("\r\n", "\n", StringComparison.Ordinal))).Append(",\n\n");

        if (ir.OnPassive.Count > 0)
        {
            sb.Append("    on_passive = function(player, character, dt)\n");
            EmitBlocks(sb, ir.OnPassive, indentLevel: 2);
            sb.Append("    end,\n\n");
        }

        EmitPhysics(sb, ir.Physics);
        EmitRendering(sb, ir.Rendering);
        EmitAnimations(sb, ir.Animations);
        EmitSkills(sb, ir.Skills);

        sb.Append("}\n\n");
        sb.Append("return Character\n");
        return sb.ToString();
    }

    private static void EmitPhysics(StringBuilder sb, PhysicsIr p)
    {
        sb.Append("    physics = {\n");
        sb.Append("        width_pct = ").Append(FormatNumber(p.WidthPct)).Append(",\n");
        sb.Append("        height_pct = ").Append(FormatNumber(p.HeightPct)).Append(",\n");
        sb.Append("        walk_speed_pct = ").Append(FormatNumber(p.WalkSpeedPct)).Append(",\n");
        sb.Append("        jump_force_pct = ").Append(FormatNumber(p.JumpForcePct)).Append(",\n");
        sb.Append("        gravity_pct = ").Append(FormatNumber(p.GravityPct)).Append(",\n");
        sb.Append("        friction = ").Append(FormatNumber(p.Friction)).Append(",\n");
        sb.Append("    },\n\n");
    }

    private static void EmitRendering(StringBuilder sb, RenderingIr r)
    {
        sb.Append("    rendering = {\n");
        sb.Append("        draw_offset_x_pct = ").Append(FormatNumber(r.DrawOffsetXPct)).Append(",\n");
        sb.Append("        draw_offset_y_pct = ").Append(FormatNumber(r.DrawOffsetYPct)).Append(",\n");
        sb.Append("        frame_width = ").Append(r.FrameWidth.ToString(CultureInfo.InvariantCulture)).Append(",\n");
        sb.Append("        frame_height = ").Append(r.FrameHeight.ToString(CultureInfo.InvariantCulture)).Append(",\n");
        if (!string.IsNullOrEmpty(r.SpriteSheet))
            sb.Append("        sprite_sheet = ").Append(LuaTokenCursor.FormatLuaStringLiteral(r.SpriteSheet)).Append(",\n");
        if (!string.IsNullOrEmpty(r.Shader))
            sb.Append("        shader = ").Append(LuaTokenCursor.FormatLuaStringLiteral(r.Shader)).Append(",\n");
        EmitColorField(sb, "        ", "body_color", r.BodyColor, r.BodyColorExpr);

        sb.Append("        parts = {\n");
        foreach (string partKey in SortedKeys(r.Parts.Keys))
        {
            PartIr part = r.Parts[partKey];
            sb.Append("            ").Append(FormatTableKey(partKey)).Append(" = {\n");
            if (!string.IsNullOrEmpty(part.SpriteSheet))
                sb.Append("                sprite_sheet = ").Append(LuaTokenCursor.FormatLuaStringLiteral(part.SpriteSheet)).Append(",\n");
            if (!string.IsNullOrEmpty(part.Shader))
                sb.Append("                shader = ").Append(LuaTokenCursor.FormatLuaStringLiteral(part.Shader)).Append(",\n");
            sb.Append("                z_order = ").Append(part.ZOrder.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (!part.Visible)
                sb.Append("                visible = false,\n");
            sb.Append("                x_offset_pct = ").Append(FormatNumber(part.OffsetXPct)).Append(",\n");
            sb.Append("                y_offset_pct = ").Append(FormatNumber(part.OffsetYPct)).Append(",\n");
            sb.Append("                width_pct = ").Append(FormatNumber(part.WidthPct)).Append(",\n");
            sb.Append("                height_pct = ").Append(FormatNumber(part.HeightPct)).Append(",\n");
            sb.Append("                rotation = ").Append(FormatNumber(part.RotationDeg)).Append(",\n");
            if (part.IsSocket)
                sb.Append("                is_socket = true,\n");
            if (part.Additive)
                sb.Append("                additive = true,\n");
            if (part.PortalMode)
                sb.Append("                portal_mode = true,\n");
            if (part.IsAtlas)
                sb.Append("                is_atlas = true,\n");
            EmitColorField(sb, "                ", "color", part.Color, part.ColorExpr);
            EmitColorField(sb, "                ", "secondary_color", part.SecondaryColor, part.SecondaryColorExpr);
            EmitColorField(sb, "                ", "glow_color", part.GlowColor, part.GlowColorExpr);
            sb.Append("            },\n");
        }
        sb.Append("        },\n");
        sb.Append("    },\n\n");
    }

    private static void EmitColorField(StringBuilder sb, string indent, string fieldName, RgbColorIr? rgb, string? expr)
    {
        if (rgb != null)
        {
            sb.Append(indent).Append(fieldName).Append(" = { ")
                .Append(rgb.R.ToString(CultureInfo.InvariantCulture)).Append(", ")
                .Append(rgb.G.ToString(CultureInfo.InvariantCulture)).Append(", ")
                .Append(rgb.B.ToString(CultureInfo.InvariantCulture)).Append(" },\n");
        }
        else if (!string.IsNullOrWhiteSpace(expr))
        {
            sb.Append(indent).Append(fieldName).Append(" = ").Append(expr).Append(",\n");
        }
    }

    private static void EmitAnimations(StringBuilder sb, Dictionary<string, AnimationClipIr> animations)
    {
        sb.Append("    animations = {\n");
        foreach (string animKey in SortedKeys(animations.Keys))
        {
            AnimationClipIr clip = animations[animKey];
            sb.Append("        ").Append(FormatTableKey(animKey)).Append(" = {\n");
            if (clip.StartFrame.HasValue)
                sb.Append("            start_frame = ").Append(clip.StartFrame.Value.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (clip.FrameCount.HasValue)
                sb.Append("            frame_count = ").Append(clip.FrameCount.Value.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (clip.Speed.HasValue)
                sb.Append("            speed = ").Append(FormatNumber(clip.Speed.Value)).Append(",\n");
            if (clip.Keyframes.Count > 0)
            {
                sb.Append("            keyframes = {\n");
                foreach (KeyframeIr kf in clip.Keyframes)
                {
                    sb.Append("                { frame = ").Append(kf.AtlasFrame.ToString(CultureInfo.InvariantCulture))
                        .Append(", duration = ").Append(kf.HoldTicks.ToString(CultureInfo.InvariantCulture))
                        .Append(", afterimage = ").Append(kf.SpawnAfterimage ? "true" : "false")
                        .Append(", weapon_x = ").Append(FormatNumber(kf.WeaponOffsetX))
                        .Append(", weapon_y = ").Append(FormatNumber(kf.WeaponOffsetY))
                        .Append(", weapon_angle = ").Append(FormatNumber(kf.WeaponAngleDeg))
                        .Append(" },\n");
                }
                sb.Append("            },\n");
            }
            sb.Append("        },\n");
        }
        sb.Append("    },\n\n");
    }

    private static void EmitSkills(StringBuilder sb, Dictionary<string, SkillIr> skills)
    {
        sb.Append("    skills = {\n");
        foreach (string skillKey in SortedKeys(skills.Keys))
        {
            SkillIr s = skills[skillKey];
            sb.Append("        ").Append(FormatTableKey(skillKey)).Append(" = {\n");
            if (!string.IsNullOrWhiteSpace(s.InputTrigger))
                sb.Append("            input_trigger = ").Append(s.InputTrigger).Append(",\n");
            sb.Append("            animation = ").Append(LuaTokenCursor.FormatLuaStringLiteral(s.Animation)).Append(",\n");
            sb.Append("            damage = ").Append(s.Damage.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("            attack_height = ").Append(LuaTokenCursor.FormatLuaStringLiteral(s.AttackHeight)).Append(",\n");
            sb.Append("            startup_frames = ").Append(s.StartupFrames.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("            active_frames = ").Append(s.ActiveFrames.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("            recovery_frames = ").Append(s.RecoveryFrames.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (s.IsHyperFrames)
            {
                sb.Append("            is_hyperframes = true,\n");
                sb.Append("            hyper_start_frame = ").Append(s.HyperStartFrame.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("            hyper_frames = ").Append(s.HyperFrames.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            }
            if (s.Hitbox != null)
            {
                sb.Append("            hitbox = { x_offset_pct = ").Append(FormatNumber(s.Hitbox.XOffsetPct))
                    .Append(", y_offset_pct = ").Append(FormatNumber(s.Hitbox.YOffsetPct))
                    .Append(", width_pct = ").Append(FormatNumber(s.Hitbox.WidthPct))
                    .Append(", height_pct = ").Append(FormatNumber(s.Hitbox.HeightPct))
                    .Append(" },\n");
            }
            sb.Append("            hitStun = ").Append(FormatNumber(s.HitStun)).Append(",\n");
            sb.Append("            cooldown_time = ").Append(FormatNumber(s.CooldownTime)).Append(",\n");
            if (s.IsBlockBreak)
                sb.Append("            is_blockbreak = true,\n");
            if (s.IsCounter)
                sb.Append("            is_counter = true,\n");
            if (s.IsCustomLogic)
                sb.Append("            is_customlogic = true,\n");

            if (s.OnCustomLogic.Count > 0)
            {
                sb.Append("            on_customlogic = function(player, character, dt)\n");
                if (NeedsFrameLocalDeclaration(s.OnCustomLogic, "f"))
                {
                    sb.Append("                local f = character.CurrentActionFrame\n");
                }
                EmitBlocks(sb, s.OnCustomLogic, indentLevel: 4);
                sb.Append("            end,\n");
            }

            if (s.OnHit.Count > 0)
            {
                sb.Append("            on_hit = function(player, target, skill)\n");
                EmitBlocks(sb, s.OnHit, indentLevel: 4);
                sb.Append("            end,\n");
            }

            if (s.OnCounter.Count > 0)
            {
                sb.Append("            on_counter = function(player, target)\n");
                EmitBlocks(sb, s.OnCounter, indentLevel: 4);
                sb.Append("            end,\n");
            }

            if (s.OnBlockBreak.Count > 0)
            {
                sb.Append("            on_blockbreak = function(player, target)\n");
                EmitBlocks(sb, s.OnBlockBreak, indentLevel: 4);
                sb.Append("            end,\n");
            }

            sb.Append("        },\n");
        }
        sb.Append("    },\n");
    }

    private static bool NeedsFrameLocalDeclaration(List<ActionBlock> blocks, string varName)
    {
        if (HasExplicitFrameLocal(blocks))
            return false;
        return UsesFrameVar(blocks, varName);
    }

    private static bool HasExplicitFrameLocal(List<ActionBlock> blocks)
    {
        foreach (ActionBlock b in blocks)
        {
            if (b is RawLuaBlock r && r.Source.TrimStart().StartsWith("local f =", StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private static bool UsesFrameVar(List<ActionBlock> blocks, string varName)
    {
        foreach (ActionBlock b in blocks)
        {
            if (b is OnFrameEqualsBlock eq && string.Equals(eq.FrameVar, varName, StringComparison.Ordinal))
                return true;
            if (b is OnFrameRangeBlock rng && string.Equals(rng.FrameVar, varName, StringComparison.Ordinal))
                return true;
            if (b is IfConditionBlock ifb)
            {
                if (UsesFrameVar(ifb.ThenBody, varName) || UsesFrameVar(ifb.ElseBody, varName))
                    return true;
                foreach (ElseIfBranch br in ifb.ElseIfBranches)
                {
                    if (UsesFrameVar(br.Body, varName)) return true;
                }
            }
            if (b is ForLoopBlock fl && UsesFrameVar(fl.Body, varName))
                return true;
        }
        return false;
    }

    private static void EmitBlocks(StringBuilder sb, List<ActionBlock> blocks, int indentLevel)
    {
        foreach (ActionBlock b in blocks)
        {
            EmitBlock(sb, b, indentLevel);
        }
    }

    private static void EmitBlock(StringBuilder sb, ActionBlock block, int indentLevel)
    {
        string ind = new string(' ', indentLevel * 4);

        switch (block)
        {
            case OnFrameEqualsBlock eq:
                sb.Append(ind).Append("if ").Append(eq.FrameVar).Append(" == ").Append(eq.Frame.ToString(CultureInfo.InvariantCulture)).Append(" then\n");
                EmitBlocks(sb, eq.Body, indentLevel + 1);
                sb.Append(ind).Append("end\n");
                break;

            case OnFrameRangeBlock rng:
                sb.Append(ind).Append("if ").Append(FormatRangeCondition(rng)).Append(" then\n");
                EmitBlocks(sb, rng.Body, indentLevel + 1);
                sb.Append(ind).Append("end\n");
                break;

            case IfConditionBlock ifb:
                sb.Append(ind).Append("if ").Append(ifb.Condition).Append(" then\n");
                EmitBlocks(sb, ifb.ThenBody, indentLevel + 1);
                foreach (ElseIfBranch br in ifb.ElseIfBranches)
                {
                    sb.Append(ind).Append("elseif ").Append(br.Condition).Append(" then\n");
                    EmitBlocks(sb, br.Body, indentLevel + 1);
                }
                if (ifb.ElseBody.Count > 0)
                {
                    sb.Append(ind).Append("else\n");
                    EmitBlocks(sb, ifb.ElseBody, indentLevel + 1);
                }
                sb.Append(ind).Append("end\n");
                break;

            case ForLoopBlock fl:
                sb.Append(ind).Append("for ").Append(fl.IteratorVar).Append(" = ")
                    .Append(fl.StartExpr).Append(", ").Append(fl.EndExpr);
                if (!string.IsNullOrWhiteSpace(fl.StepExpr))
                    sb.Append(", ").Append(fl.StepExpr);
                sb.Append(" do\n");
                EmitBlocks(sb, fl.Body, indentLevel + 1);
                sb.Append(ind).Append("end\n");
                break;

            case LerpPartWindowBlock lp:
                sb.Append(ind).Append("LerpPart(").Append(lp.Target).Append(", ")
                    .Append(LuaTokenCursor.FormatLuaStringLiteral(lp.PartName)).Append(", ")
                    .Append(lp.X0).Append(", ").Append(lp.Y0).Append(", ").Append(lp.R0).Append(", ")
                    .Append(lp.X1).Append(", ").Append(lp.Y1).Append(", ").Append(lp.R1).Append(", ")
                    .Append(lp.TExpr).Append(")\n");
                break;

            case SetPartOffsetBlock spo:
                sb.Append(ind).Append(spo.Target).Append(":SetPartOffset(")
                    .Append(LuaTokenCursor.FormatLuaStringLiteral(spo.PartName)).Append(", ")
                    .Append(spo.X).Append(", ").Append(spo.Y).Append(", ").Append(spo.Rotation).Append(")\n");
                break;

            case SetPartVisibleBlock spv:
                sb.Append(ind).Append(spv.Target).Append(":SetPartVisible(")
                    .Append(LuaTokenCursor.FormatLuaStringLiteral(spv.PartName)).Append(", ")
                    .Append(spv.VisibleExpr).Append(")\n");
                break;

            case SetShaderUniformBlock ssu:
                sb.Append(ind).Append(ssu.Target).Append(':').Append(ssu.Method).Append('(');
                if (!string.IsNullOrEmpty(ssu.PartName))
                    sb.Append(LuaTokenCursor.FormatLuaStringLiteral(ssu.PartName)).Append(", ");
                sb.Append(LuaTokenCursor.FormatLuaStringLiteral(ssu.UniformName));
                foreach (string v in ssu.Values)
                    sb.Append(", ").Append(v);
                sb.Append(")\n");
                break;

            case SpawnAfterimageBlock sai:
                sb.Append(ind).Append(sai.Target).Append(":SpawnAfterimage(").Append(string.Join(", ", sai.Args)).Append(")\n");
                break;

            case SetVelocityBlock sv:
                sb.Append(ind).Append(sv.Target).Append(":SetVelocity(").Append(sv.Vx).Append(", ").Append(sv.Vy).Append(")\n");
                break;

            case TranslateBlock tr:
                sb.Append(ind).Append(tr.Target).Append(":Translate(").Append(tr.Dx).Append(", ").Append(tr.Dy).Append(")\n");
                break;

            case TeleportCleanBlock tc:
                sb.Append(ind).Append(tc.Target).Append(".Position = NewVec2(").Append(tc.X).Append(", ").Append(tc.Y).Append(")\n");
                sb.Append(ind).Append(tc.Target).Append(":SavePreviousState()\n");
                if (tc.ZeroVelocity)
                    sb.Append(ind).Append(tc.Target).Append(":SetVelocity(0, 0)\n");
                break;

            case SetCustomDataBlock scd:
                sb.Append(ind).Append(scd.Target).Append(".CustomData[")
                    .Append(LuaTokenCursor.FormatLuaStringLiteral(scd.Key)).Append("] = ").Append(scd.ValueExpr).Append('\n');
                break;

            case ApplyHitForceBlock ahf:
                sb.Append(ind).Append("ApplyHitForce(").Append(ahf.Attacker).Append(", ").Append(ahf.Defender)
                    .Append(", ").Append(ahf.Damage).Append(", ").Append(ahf.HitStun).Append(", ").Append(ahf.KnockbackPct);
                if (!string.IsNullOrWhiteSpace(ahf.VerticalBoostPct))
                    sb.Append(", ").Append(ahf.VerticalBoostPct);
                sb.Append(")\n");
                break;

            case ApplyLaunchForceBlock alf:
                sb.Append(ind).Append("ApplyLaunchForce(").Append(alf.Attacker).Append(", ").Append(alf.Defender)
                    .Append(", ").Append(alf.Damage).Append(", ").Append(alf.HitStun)
                    .Append(", ").Append(alf.HorizontalPct).Append(", ").Append(alf.VerticalPct).Append(")\n");
                break;

            case SetHitboxBlock shb:
                sb.Append(ind).Append("SetHitbox(").Append(shb.SkillExpr)
                    .Append(", ").Append(shb.XOffsetPct).Append(", ").Append(shb.YOffsetPct)
                    .Append(", ").Append(shb.WidthPct).Append(", ").Append(shb.HeightPct).Append(")\n");
                break;

            case SetHitstopBlock shs:
                sb.Append(ind).Append("SetHitstop(").Append(shs.Frames).Append(")\n");
                break;

            case SpawnProjectileBlock sp:
                EmitSpawnProjectile(sb, sp, indentLevel, ind);
                break;

            case SpawnVFXBlock vfx:
                EmitSpawnVfx(sb, vfx, indentLevel, ind);
                break;

            case PlaySkillSfxBlock sfx:
                sb.Append(ind).Append("PlaySkillSfx(").Append(sfx.Owner).Append(", ");
                sb.Append(sfx.IsRawExpression ? sfx.SfxKey : $"SFX.{sfx.SfxKey}");
                if (sfx.Overrides.Count > 0)
                {
                    sb.Append(", { ");
                    bool first = true;
                    foreach (string k in SortedKeys(sfx.Overrides.Keys))
                    {
                        if (!first) sb.Append(", ");
                        first = false;
                        sb.Append(FormatTableKey(k)).Append(" = ").Append(sfx.Overrides[k]);
                    }
                    sb.Append(" }");
                }
                sb.Append(")\n");
                break;

            case CameraOrPostFXBlock cam:
                sb.Append(ind).Append(cam.FunctionName).Append('(').Append(string.Join(", ", cam.Args)).Append(")\n");
                break;

            case RawLuaBlock raw:
                EmitRawLines(sb, raw.Source, indentLevel);
                break;

            default:
                throw new NotSupportedException($"Unsupported ActionBlock type: {block.GetType().Name}");
        }
    }

    private static void EmitSpawnProjectile(StringBuilder sb, SpawnProjectileBlock sp, int indentLevel, string ind)
    {
        sb.Append(ind);
        if (!string.IsNullOrWhiteSpace(sp.AssignToVar))
        {
            if (sp.IsLocalAssign) sb.Append("local ");
            sb.Append(sp.AssignToVar).Append(" = ");
        }
        sb.Append("CreateProjectile(").Append(sp.Owner).Append(", {\n");

        string childInd = new string(' ', (indentLevel + 1) * 4);
        foreach (string key in SortedKeys(sp.ConfigFields.Keys))
        {
            sb.Append(childInd).Append(FormatTableKey(key)).Append(" = ").Append(sp.ConfigFields[key]).Append(",\n");
        }

        if (sp.Trajectory.Count > 0)
        {
            sb.Append(childInd).Append("trajectory = function(").Append(sp.TrajectoryProjParam).Append(", ").Append(sp.TrajectoryDtParam).Append(")\n");
            EmitBlocks(sb, sp.Trajectory, indentLevel + 2);
            sb.Append(childInd).Append("end,\n");
        }
        else if (!string.IsNullOrWhiteSpace(sp.TrajectoryPresetExpr))
        {
            sb.Append(childInd).Append("trajectory = ").Append(sp.TrajectoryPresetExpr).Append(",\n");
        }

        if (sp.OnHit.Count > 0)
        {
            sb.Append(childInd).Append("on_hit = function(player, target, ").Append(sp.OnHitProjParam).Append(")\n");
            EmitBlocks(sb, sp.OnHit, indentLevel + 2);
            sb.Append(childInd).Append("end,\n");
        }

        sb.Append(ind).Append("})\n");
    }

    private static void EmitSpawnVfx(StringBuilder sb, SpawnVFXBlock vfx, int indentLevel, string ind)
    {
        sb.Append(ind).Append("SpawnVFX(").Append(vfx.Owner).Append(", {\n");
        string childInd = new string(' ', (indentLevel + 1) * 4);
        foreach (string key in SortedKeys(vfx.ConfigFields.Keys))
        {
            sb.Append(childInd).Append(FormatTableKey(key)).Append(" = ").Append(vfx.ConfigFields[key]).Append(",\n");
        }
        sb.Append(ind).Append("})\n");
    }

    private static string FormatRangeCondition(OnFrameRangeBlock rng)
    {
        string lowerOp = rng.StartExclusive ? ">" : ">=";
        if (rng.StartFrame.HasValue && rng.EndFrame.HasValue)
        {
            return $"{rng.FrameVar} {lowerOp} {rng.StartFrame.Value.ToString(CultureInfo.InvariantCulture)} and {rng.FrameVar} <= {rng.EndFrame.Value.ToString(CultureInfo.InvariantCulture)}";
        }
        if (rng.StartFrame.HasValue)
        {
            return $"{rng.FrameVar} {lowerOp} {rng.StartFrame.Value.ToString(CultureInfo.InvariantCulture)}";
        }
        if (rng.EndFrame.HasValue)
        {
            return $"{rng.FrameVar} <= {rng.EndFrame.Value.ToString(CultureInfo.InvariantCulture)}";
        }
        return "true";
    }

    private static void EmitRawLines(StringBuilder sb, string source, int indentLevel)
    {
        string normalized = (source ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal).Trim('\n');
        if (normalized.Length == 0) return;

        string ind = new string(' ', indentLevel * 4);
        string[] lines = normalized.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
            {
                sb.Append('\n');
            }
            else
            {
                sb.Append(ind).Append(lines[i]).Append('\n');
            }
        }
    }

    private static List<string> SortedKeys(IEnumerable<string> keys)
    {
        var list = new List<string>(keys);
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    private static string FormatNumber(double value)
    {
        double v = value == 0.0 ? 0.0 : value;
        return v.ToString("G15", CultureInfo.InvariantCulture);
    }

    private static string FormatTableKey(string key)
    {
        if (IsValidLuaIdentifier(key))
            return key;
        return "[" + LuaTokenCursor.FormatLuaStringLiteral(key) + "]";
    }

    private static bool IsValidLuaIdentifier(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        if (!(char.IsLetter(s[0]) || s[0] == '_')) return false;
        for (int i = 1; i < s.Length; i++)
        {
            if (!(char.IsLetterOrDigit(s[i]) || s[i] == '_')) return false;
        }
        return s is not ("and" or "break" or "do" or "else" or "elseif" or "end" or "false" or "for" or
            "function" or "goto" or "if" or "in" or "local" or "nil" or "not" or "or" or
            "repeat" or "return" or "then" or "true" or "until" or "while");
    }
}
