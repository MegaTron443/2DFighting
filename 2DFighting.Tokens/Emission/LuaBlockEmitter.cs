using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TwoDFighting.Tokens;

internal static class LuaBlockEmitter
{
    public static bool NeedsFrameLocalDeclaration(List<ActionBlock> blocks, string varName)
    {
        foreach (ActionBlock b in blocks)
        {
            if (b is RawLuaBlock r && r.Source.TrimStart().StartsWith("local f =", StringComparison.Ordinal))
                return false;
        }
        return UsesFrameVar(blocks, varName);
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
                    if (UsesFrameVar(br.Body, varName)) return true;
            }
            if (b is ForLoopBlock fl && UsesFrameVar(fl.Body, varName))
                return true;
        }
        return false;
    }

    public static void EmitBlocks(StringBuilder sb, List<ActionBlock> blocks, int indentLevel)
    {
        foreach (ActionBlock b in blocks)
            EmitBlock(sb, b, indentLevel);
    }

    public static void EmitBlock(StringBuilder sb, ActionBlock block, int indentLevel)
    {
        string ind = new string(' ', indentLevel * 4);
        sb.Append(ind).Append("-- START ID:").Append(block.Id).Append(" VisualBlock:").Append(block.Type).Append('\n');
        EmitBlockBody(sb, block, indentLevel, ind);
        sb.Append(ind).Append("-- END ID:").Append(block.Id).Append(" VisualBlock:").Append(block.Type).Append('\n');
    }

    private static void EmitBlockBody(StringBuilder sb, ActionBlock block, int indentLevel, string ind)
    {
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
                foreach (string v in ssu.Values) sb.Append(", ").Append(v);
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
                if (tc.ZeroVelocity) sb.Append(ind).Append(tc.Target).Append(":SetVelocity(0, 0)\n");
                break;

            case SetCustomDataBlock scd:
                sb.Append(ind).Append(scd.Target).Append(".CustomData[")
                    .Append(LuaTokenCursor.FormatLuaStringLiteral(scd.Key)).Append("] = ").Append(scd.ValueExpr).Append('\n');
                break;

            case ApplyHitForceBlock ahf:
                sb.Append(ind).Append("ApplyHitForce(").Append(ahf.Attacker).Append(", ").Append(ahf.Defender)
                    .Append(", ").Append(ahf.Damage).Append(", ").Append(ahf.HitStun).Append(", ").Append(ahf.KnockbackPct);
                if (!string.IsNullOrWhiteSpace(ahf.VerticalBoostPct)) sb.Append(", ").Append(ahf.VerticalBoostPct);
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
            sb.Append(childInd).Append(FormatTableKey(key)).Append(" = ").Append(sp.ConfigFields[key]).Append(",\n");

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
            sb.Append(childInd).Append(FormatTableKey(key)).Append(" = ").Append(vfx.ConfigFields[key]).Append(",\n");
        sb.Append(ind).Append("})\n");
    }

    private static string FormatRangeCondition(OnFrameRangeBlock rng)
    {
        string lowerOp = rng.StartExclusive ? ">" : ">=";
        if (rng.StartFrame.HasValue && rng.EndFrame.HasValue)
            return $"{rng.FrameVar} {lowerOp} {rng.StartFrame.Value.ToString(CultureInfo.InvariantCulture)} and {rng.FrameVar} <= {rng.EndFrame.Value.ToString(CultureInfo.InvariantCulture)}";
        if (rng.StartFrame.HasValue)
            return $"{rng.FrameVar} {lowerOp} {rng.StartFrame.Value.ToString(CultureInfo.InvariantCulture)}";
        if (rng.EndFrame.HasValue)
            return $"{rng.FrameVar} <= {rng.EndFrame.Value.ToString(CultureInfo.InvariantCulture)}";
        return "true";
    }

    public static void EmitRawLines(StringBuilder sb, string source, int indentLevel)
    {
        string normalized = (source ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal).Trim('\n');
        if (normalized.Length == 0) return;

        string ind = new string(' ', indentLevel * 4);
        foreach (string line in normalized.Split('\n'))
        {
            if (line.Length == 0) sb.Append('\n');
            else sb.Append(ind).Append(line).Append('\n');
        }
    }

    public static List<string> SortedKeys(IEnumerable<string> keys)
    {
        var list = new List<string>(keys);
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    public static string FormatTableKey(string key)
    {
        if (IsValidLuaIdentifier(key)) return key;
        return "[" + LuaTokenCursor.FormatLuaStringLiteral(key) + "]";
    }

    private static bool IsValidLuaIdentifier(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        if (!(char.IsLetter(s[0]) || s[0] == '_')) return false;
        for (int i = 1; i < s.Length; i++)
            if (!(char.IsLetterOrDigit(s[i]) || s[i] == '_')) return false;
        return s is not ("and" or "break" or "do" or "else" or "elseif" or "end" or "false" or "for" or
            "function" or "goto" or "if" or "in" or "local" or "nil" or "not" or "or" or
            "repeat" or "return" or "then" or "true" or "until" or "while");
    }
}
