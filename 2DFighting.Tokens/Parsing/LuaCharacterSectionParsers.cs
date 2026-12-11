using System;
using System.Collections.Generic;

namespace TwoDFighting.Tokens;

internal static class LuaCharacterSectionParsers
{
    public static void ParseSfxBank(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string key = ReadTableKey(c);
            c.ExpectSymbol("=");
            c.ExpectSymbol("{");

            var sfx = new SfxDef();
            while (!c.IsAtEnd && !c.CheckSymbol("}"))
            {
                string fk = ReadTableKey(c);
                c.ExpectSymbol("=");
                switch (fk)
                {
                    case "sound":
                    case "name":
                    case "synth":
                        sfx.Sound = c.Expect(LuaTokenKind.String).Value;
                        break;
                    case "pitch": sfx.Pitch = ReadNumberOrConstant(c, ir.Constants); break;
                    case "volume": sfx.Volume = ReadNumberOrConstant(c, ir.Constants); break;
                    case "pitch_jitter": sfx.PitchJitter = ReadNumberOrConstant(c, ir.Constants); break;
                    case "volume_jitter": sfx.VolumeJitter = ReadNumberOrConstant(c, ir.Constants); break;
                    case "duck_world": sfx.DuckWorld = ReadNumberOrConstant(c, ir.Constants); break;
                    case "duck_frames": sfx.DuckFrames = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "duck_recovery": sfx.DuckRecovery = ReadNumberOrConstant(c, ir.Constants); break;
                    default: c.ConsumeExpression(); break;
                }
                if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
            }
            c.ExpectSymbol("}");
            ir.SfxBank[key] = sfx;

            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    public static void ParsePhysicsTable(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string k = ReadTableKey(c);
            c.ExpectSymbol("=");
            double v = ReadNumberOrConstant(c, ir.Constants);
            switch (k)
            {
                case "width_pct": ir.Physics.WidthPct = v; break;
                case "height_pct": ir.Physics.HeightPct = v; break;
                case "walk_speed_pct": ir.Physics.WalkSpeedPct = v; break;
                case "jump_force_pct": ir.Physics.JumpForcePct = v; break;
                case "gravity_pct": ir.Physics.GravityPct = v; break;
                case "friction": ir.Physics.Friction = v; break;
            }
            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    public static void ParseRenderingTable(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string k = ReadTableKey(c);
            c.ExpectSymbol("=");
            switch (k)
            {
                case "draw_offset_x_pct": ir.Rendering.DrawOffsetXPct = ReadNumberOrConstant(c, ir.Constants); break;
                case "draw_offset_y_pct": ir.Rendering.DrawOffsetYPct = ReadNumberOrConstant(c, ir.Constants); break;
                case "frame_width": ir.Rendering.FrameWidth = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                case "frame_height": ir.Rendering.FrameHeight = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                case "sprite_sheet": ir.Rendering.SpriteSheet = c.Expect(LuaTokenKind.String).Value; break;
                case "shader": ir.Rendering.Shader = c.Expect(LuaTokenKind.String).Value; break;
                case "body_color":
                {
                    var (rgb, expr) = ReadColorValue(c);
                    ir.Rendering.BodyColor = rgb;
                    ir.Rendering.BodyColorExpr = expr;
                    break;
                }
                case "parts": ParsePartsTable(c, ir); break;
                default: c.ConsumeExpression(); break;
            }
            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    private static void ParsePartsTable(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string partName = ReadTableKey(c);
            c.ExpectSymbol("=");
            c.ExpectSymbol("{");

            var part = new PartIr { Name = partName };
            while (!c.IsAtEnd && !c.CheckSymbol("}"))
            {
                string pk = ReadTableKey(c);
                c.ExpectSymbol("=");
                switch (pk)
                {
                    case "sprite_sheet": part.SpriteSheet = c.Expect(LuaTokenKind.String).Value; break;
                    case "shader": part.Shader = c.Expect(LuaTokenKind.String).Value; break;
                    case "z_order": part.ZOrder = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "visible": part.Visible = ReadBoolValue(c); break;
                    case "x_offset_pct": part.OffsetXPct = ReadNumberOrConstant(c, ir.Constants); break;
                    case "y_offset_pct": part.OffsetYPct = ReadNumberOrConstant(c, ir.Constants); break;
                    case "width_pct": part.WidthPct = ReadNumberOrConstant(c, ir.Constants); break;
                    case "height_pct": part.HeightPct = ReadNumberOrConstant(c, ir.Constants); break;
                    case "rotation": part.RotationDeg = ReadNumberOrConstant(c, ir.Constants); break;
                    case "is_socket": part.IsSocket = ReadBoolValue(c); break;
                    case "additive": part.Additive = ReadBoolValue(c); break;
                    case "portal_mode": part.PortalMode = ReadBoolValue(c); break;
                    case "is_atlas": part.IsAtlas = ReadBoolValue(c); break;
                    case "color":
                    {
                        var (rgb, expr) = ReadColorValue(c);
                        part.Color = rgb;
                        part.ColorExpr = expr;
                        break;
                    }
                    case "secondary_color":
                    {
                        var (rgb, expr) = ReadColorValue(c);
                        part.SecondaryColor = rgb;
                        part.SecondaryColorExpr = expr;
                        break;
                    }
                    case "glow_color":
                    {
                        var (rgb, expr) = ReadColorValue(c);
                        part.GlowColor = rgb;
                        part.GlowColorExpr = expr;
                        break;
                    }
                    default: c.ConsumeExpression(); break;
                }
                if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
            }
            c.ExpectSymbol("}");
            ir.Rendering.Parts[partName] = part;

            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    public static void ParseAnimationsTable(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string clipName = ReadTableKey(c);
            c.ExpectSymbol("=");
            c.ExpectSymbol("{");

            var clip = new AnimationClipIr { Name = clipName };
            while (!c.IsAtEnd && !c.CheckSymbol("}"))
            {
                string ak = ReadTableKey(c);
                c.ExpectSymbol("=");
                switch (ak)
                {
                    case "start_frame": clip.StartFrame = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "frame_count": clip.FrameCount = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "speed": clip.Speed = ReadNumberOrConstant(c, ir.Constants); break;
                    case "keyframes": ParseKeyframesArray(c, clip, ir.Constants); break;
                    default: c.ConsumeExpression(); break;
                }
                if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
            }
            c.ExpectSymbol("}");
            ir.Animations[clipName] = clip;

            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    private static void ParseKeyframesArray(LuaTokenCursor c, AnimationClipIr clip, Dictionary<string, double> constants)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            c.ExpectSymbol("{");
            var kf = new KeyframeIr();
            while (!c.IsAtEnd && !c.CheckSymbol("}"))
            {
                string kk = ReadTableKey(c);
                c.ExpectSymbol("=");
                switch (kk)
                {
                    case "frame": kf.AtlasFrame = (int)Math.Round(ReadNumberOrConstant(c, constants)); break;
                    case "duration": kf.HoldTicks = (int)Math.Round(ReadNumberOrConstant(c, constants)); break;
                    case "afterimage": kf.SpawnAfterimage = ReadBoolValue(c); break;
                    case "weapon_x": kf.WeaponOffsetX = ReadNumberOrConstant(c, constants); break;
                    case "weapon_y": kf.WeaponOffsetY = ReadNumberOrConstant(c, constants); break;
                    case "weapon_angle": kf.WeaponAngleDeg = ReadNumberOrConstant(c, constants); break;
                    default: c.ConsumeExpression(); break;
                }
                if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
            }
            c.ExpectSymbol("}");
            clip.Keyframes.Add(kf);

            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    public static void ParseSkillsTable(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string skillName = ReadTableKey(c);
            c.ExpectSymbol("=");
            c.ExpectSymbol("{");

            var skill = new SkillIr { Name = skillName, Animation = skillName };
            while (!c.IsAtEnd && !c.CheckSymbol("}"))
            {
                string sk = ReadTableKey(c);
                c.ExpectSymbol("=");
                switch (sk)
                {
                    case "input_trigger": skill.InputTrigger = c.ReadExpressionFormatted(); break;
                    case "animation": skill.Animation = c.Expect(LuaTokenKind.String).Value; break;
                    case "damage": skill.Damage = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "attack_height": skill.AttackHeight = c.Expect(LuaTokenKind.String).Value.ToLowerInvariant(); break;
                    case "startup_frames": skill.StartupFrames = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "active_frames": skill.ActiveFrames = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "recovery_frames": skill.RecoveryFrames = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "is_hyperframes": skill.IsHyperFrames = ReadBoolValue(c); break;
                    case "hyper_start_frame": skill.HyperStartFrame = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "hyper_frames": skill.HyperFrames = (int)Math.Round(ReadNumberOrConstant(c, ir.Constants)); break;
                    case "hitbox": skill.Hitbox = ParseHitboxTable(c, ir.Constants); break;
                    case "hitStun": skill.HitStun = ReadNumberOrConstant(c, ir.Constants); break;
                    case "cooldown_time": skill.CooldownTime = ReadNumberOrConstant(c, ir.Constants); break;
                    case "is_blockbreak": skill.IsBlockBreak = ReadBoolValue(c); break;
                    case "is_counter": skill.IsCounter = ReadBoolValue(c); break;
                    case "is_customlogic": skill.IsCustomLogic = ReadBoolValue(c); break;
                    case "on_customlogic": skill.OnCustomLogic = ParseFunctionBlock(c, isCustomLogicRoot: true); break;
                    case "on_hit": skill.OnHit = ParseFunctionBlock(c, isCustomLogicRoot: false); break;
                    case "on_counter": skill.OnCounter = ParseFunctionBlock(c, isCustomLogicRoot: false); break;
                    case "on_blockbreak": skill.OnBlockBreak = ParseFunctionBlock(c, isCustomLogicRoot: false); break;
                    default: c.ConsumeExpression(); break;
                }
                if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
            }
            c.ExpectSymbol("}");
            ir.Skills[skillName] = skill;

            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }

    private static HitboxIr ParseHitboxTable(LuaTokenCursor c, Dictionary<string, double> constants)
    {
        c.ExpectSymbol("{");
        var hb = new HitboxIr();
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string k = ReadTableKey(c);
            c.ExpectSymbol("=");
            double v = ReadNumberOrConstant(c, constants);
            switch (k)
            {
                case "x_offset_pct":
                case "x_offset": hb.XOffsetPct = v; break;
                case "y_offset_pct":
                case "y_offset": hb.YOffsetPct = v; break;
                case "width_pct":
                case "width": hb.WidthPct = v; break;
                case "height_pct":
                case "height": hb.HeightPct = v; break;
            }
            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
        return hb;
    }

    public static List<ActionBlock> ParseFunctionBlock(LuaTokenCursor c, bool isCustomLogicRoot)
    {
        c.ExpectKeyword("function");
        c.ExpectSymbol("(");
        while (!c.IsAtEnd && !c.CheckSymbol(")")) c.Index++;
        c.ExpectSymbol(")");
        var parser = new LuaBlockParser(c);
        List<ActionBlock> body = parser.ParseBlock(isCustomLogicRoot, "end");
        c.ExpectKeyword("end");
        return body;
    }

    public static string ReadTableKey(LuaTokenCursor c)
    {
        if (c.MatchSymbol("["))
        {
            string key = c.Expect(LuaTokenKind.String).Value;
            c.ExpectSymbol("]");
            return key;
        }
        if (c.Check(LuaTokenKind.Identifier))
            return c.Expect(LuaTokenKind.Identifier).Value;

        throw new FormatException($"Expected table field key at line {c.Current.Line}, found '{c.Current.Value}'.");
    }

    private static double ReadNumberOrConstant(LuaTokenCursor c, Dictionary<string, double> constants)
    {
        if (c.TryReadSignedNumber(out double num)) return num;

        double sign = 1.0;
        if (c.MatchSymbol("-")) sign = -1.0;
        if (c.Check(LuaTokenKind.Identifier) && constants.TryGetValue(c.Current.Value, out double cVal))
        {
            c.Index++;
            return sign * cVal;
        }

        LuaToken t = c.Current;
        throw new FormatException($"Expected numeric literal or constant at line {t.Line}, found '{t.Value}'.");
    }

    private static bool ReadBoolValue(LuaTokenCursor c)
    {
        if (c.TryReadBool(out bool val)) return val;
        LuaToken t = c.Current;
        throw new FormatException($"Expected boolean literal at line {t.Line}, found '{t.Value}'.");
    }

    private static (RgbColorIr? Rgb, string? Expr) ReadColorValue(LuaTokenCursor c)
    {
        if (c.CheckSymbol("{"))
        {
            c.ExpectSymbol("{");
            int r = (int)Math.Round(ReadSimpleSignedInt(c));
            c.ExpectSymbol(",");
            int g = (int)Math.Round(ReadSimpleSignedInt(c));
            c.ExpectSymbol(",");
            int b = (int)Math.Round(ReadSimpleSignedInt(c));
            c.MatchSymbol(",");
            c.ExpectSymbol("}");
            return (new RgbColorIr(r, g, b), null);
        }
        return (null, c.ReadExpressionFormatted());
    }

    private static double ReadSimpleSignedInt(LuaTokenCursor c)
    {
        if (c.TryReadSignedNumber(out double v)) return v;
        throw new FormatException($"Expected RGB integer component at line {c.Current.Line}, found '{c.Current.Value}'.");
    }
}
