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
        BlockIdAssigner.EnsureDeterministicIds(ir);

        var sb = new StringBuilder(8192);

        if (ir.Constants.Count > 0)
        {
            foreach (string key in LuaBlockEmitter.SortedKeys(ir.Constants.Keys))
                sb.Append("local ").Append(key).Append(" = ").Append(FormatNumber(ir.Constants[key])).Append('\n');
            sb.Append('\n');
        }

        if (ir.SfxBank.Count > 0)
        {
            sb.Append("local SFX = {\n");
            foreach (string key in LuaBlockEmitter.SortedKeys(ir.SfxBank.Keys))
            {
                SfxDef sfx = ir.SfxBank[key];
                sb.Append("    ").Append(key).Append(" = { ");
                sb.Append("sound = ").Append(LuaTokenCursor.FormatLuaStringLiteral(sfx.Sound));
                sb.Append(", pitch = ").Append(FormatNumber(sfx.Pitch));
                sb.Append(", volume = ").Append(FormatNumber(sfx.Volume));
                if (sfx.PitchJitter.HasValue) sb.Append(", pitch_jitter = ").Append(FormatNumber(sfx.PitchJitter.Value));
                if (sfx.VolumeJitter.HasValue) sb.Append(", volume_jitter = ").Append(FormatNumber(sfx.VolumeJitter.Value));
                if (sfx.DuckWorld.HasValue) sb.Append(", duck_world = ").Append(FormatNumber(sfx.DuckWorld.Value));
                if (sfx.DuckFrames.HasValue) sb.Append(", duck_frames = ").Append(sfx.DuckFrames.Value.ToString(CultureInfo.InvariantCulture));
                if (sfx.DuckRecovery.HasValue) sb.Append(", duck_recovery = ").Append(FormatNumber(sfx.DuckRecovery.Value));
                sb.Append(" },\n");
            }
            sb.Append("}\n\n");
        }

        foreach (RawLuaBlock prelude in ir.PreludeBlocks)
        {
            sb.Append("-- START ID:").Append(prelude.Id).Append(" VisualBlock:").Append(prelude.Type).Append('\n');
            LuaBlockEmitter.EmitRawLines(sb, prelude.Source, indentLevel: 0);
            sb.Append("-- END ID:").Append(prelude.Id).Append(" VisualBlock:").Append(prelude.Type).Append('\n');
            sb.Append('\n');
        }

        sb.Append("local Character = {\n");
        sb.Append("    name = ").Append(LuaTokenCursor.FormatLuaStringLiteral(ir.Name)).Append(",\n");
        sb.Append("    description = ").Append(LuaTokenCursor.FormatLuaStringLiteral(ir.Description.Replace("\r\n", "\n", StringComparison.Ordinal))).Append(",\n\n");

        if (ir.OnPassive.Count > 0)
        {
            sb.Append("    on_passive = function(player, character, dt)\n");
            LuaBlockEmitter.EmitBlocks(sb, ir.OnPassive, indentLevel: 2);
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
        foreach (string partKey in LuaBlockEmitter.SortedKeys(r.Parts.Keys))
        {
            PartIr part = r.Parts[partKey];
            sb.Append("            ").Append(LuaBlockEmitter.FormatTableKey(partKey)).Append(" = {\n");
            if (!string.IsNullOrEmpty(part.SpriteSheet))
                sb.Append("                sprite_sheet = ").Append(LuaTokenCursor.FormatLuaStringLiteral(part.SpriteSheet)).Append(",\n");
            if (!string.IsNullOrEmpty(part.Shader))
                sb.Append("                shader = ").Append(LuaTokenCursor.FormatLuaStringLiteral(part.Shader)).Append(",\n");
            sb.Append("                z_order = ").Append(part.ZOrder.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (!part.Visible) sb.Append("                visible = false,\n");
            sb.Append("                x_offset_pct = ").Append(FormatNumber(part.OffsetXPct)).Append(",\n");
            sb.Append("                y_offset_pct = ").Append(FormatNumber(part.OffsetYPct)).Append(",\n");
            sb.Append("                width_pct = ").Append(FormatNumber(part.WidthPct)).Append(",\n");
            sb.Append("                height_pct = ").Append(FormatNumber(part.HeightPct)).Append(",\n");
            sb.Append("                rotation = ").Append(FormatNumber(part.RotationDeg)).Append(",\n");
            if (part.IsSocket) sb.Append("                is_socket = true,\n");
            if (part.Additive) sb.Append("                additive = true,\n");
            if (part.PortalMode) sb.Append("                portal_mode = true,\n");
            if (part.IsAtlas) sb.Append("                is_atlas = true,\n");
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
        foreach (string animKey in LuaBlockEmitter.SortedKeys(animations.Keys))
        {
            AnimationClipIr clip = animations[animKey];
            sb.Append("        ").Append(LuaBlockEmitter.FormatTableKey(animKey)).Append(" = {\n");
            if (clip.StartFrame.HasValue) sb.Append("            start_frame = ").Append(clip.StartFrame.Value.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (clip.FrameCount.HasValue) sb.Append("            frame_count = ").Append(clip.FrameCount.Value.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            if (clip.Speed.HasValue) sb.Append("            speed = ").Append(FormatNumber(clip.Speed.Value)).Append(",\n");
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
        foreach (string skillKey in LuaBlockEmitter.SortedKeys(skills.Keys))
        {
            SkillIr s = skills[skillKey];
            sb.Append("        ").Append(LuaBlockEmitter.FormatTableKey(skillKey)).Append(" = {\n");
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
            if (s.IsBlockBreak) sb.Append("            is_blockbreak = true,\n");
            if (s.IsCounter) sb.Append("            is_counter = true,\n");
            if (s.IsCustomLogic) sb.Append("            is_customlogic = true,\n");

            if (s.OnCustomLogic.Count > 0)
            {
                sb.Append("            on_customlogic = function(player, character, dt)\n");
                if (LuaBlockEmitter.NeedsFrameLocalDeclaration(s.OnCustomLogic, "f"))
                    sb.Append("                local f = character.CurrentActionFrame\n");
                LuaBlockEmitter.EmitBlocks(sb, s.OnCustomLogic, indentLevel: 4);
                sb.Append("            end,\n");
            }

            if (s.OnHit.Count > 0)
            {
                sb.Append("            on_hit = function(player, target, skill)\n");
                LuaBlockEmitter.EmitBlocks(sb, s.OnHit, indentLevel: 4);
                sb.Append("            end,\n");
            }

            if (s.OnCounter.Count > 0)
            {
                sb.Append("            on_counter = function(player, target)\n");
                LuaBlockEmitter.EmitBlocks(sb, s.OnCounter, indentLevel: 4);
                sb.Append("            end,\n");
            }

            if (s.OnBlockBreak.Count > 0)
            {
                sb.Append("            on_blockbreak = function(player, target)\n");
                LuaBlockEmitter.EmitBlocks(sb, s.OnBlockBreak, indentLevel: 4);
                sb.Append("            end,\n");
            }

            sb.Append("        },\n");
        }
        sb.Append("    },\n");
    }

    private static string FormatNumber(double value) =>
        (value == 0.0 ? 0.0 : value).ToString("G15", CultureInfo.InvariantCulture);
}
