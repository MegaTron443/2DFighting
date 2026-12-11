using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace TwoDFighting.Tokens;

/// <summary>
/// Serializes <see cref="ActionBlock"/> trees and callback containers into deterministic AvaloniaXML elements
/// bracketed with visual block boundary comments.
/// </summary>
internal static class AvaloniaXmlBlockWriter
{
    private const string Ns = IrToAvaloniaXmlSerializer.DefaultNamespace;

    internal static void WriteCallbackSection(XmlWriter w, string elementName, List<ActionBlock> blocks)
    {
        if (blocks.Count == 0) return;
        w.WriteStartElement(elementName, Ns);
        foreach (ActionBlock b in blocks)
            WriteActionBlock(w, b);
        w.WriteEndElement();
    }

    internal static void WriteTextOrCData(XmlWriter w, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            w.WriteString(string.Empty);
            return;
        }
        if (!text.Contains("]]>", StringComparison.Ordinal))
            w.WriteCData(text);
        else
            w.WriteString(text);
    }

    internal static List<string> SortedKeys(IEnumerable<string> keys)
    {
        var list = new List<string>(keys);
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    private static void WriteBlockHeader(XmlWriter w, string elementName, ActionBlock block)
    {
        w.WriteComment($" START ID:{block.Id} VisualBlock:{block.Type} ");
        w.WriteStartElement(elementName, Ns);
        if (!string.IsNullOrEmpty(block.Id))
            w.WriteAttributeString("Id", block.Id);
        w.WriteAttributeString("BlockType", block.Type.ToString());
    }

    private static void WriteBlockFooter(XmlWriter w, ActionBlock block)
    {
        w.WriteEndElement();
        w.WriteComment($" END ID:{block.Id} VisualBlock:{block.Type} ");
    }

    internal static void WriteActionBlock(XmlWriter w, ActionBlock block)
    {
        switch (block)
        {
            case OnFrameEqualsBlock eq:
                WriteBlockHeader(w, "OnFrameEquals", block);
                w.WriteAttributeString("Frame", eq.Frame.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("FrameVar", eq.FrameVar);
                foreach (ActionBlock child in eq.Body) WriteActionBlock(w, child);
                WriteBlockFooter(w, block);
                break;

            case OnFrameRangeBlock rng:
                WriteBlockHeader(w, "OnFrameRange", block);
                if (rng.StartFrame.HasValue)
                    w.WriteAttributeString("StartFrame", rng.StartFrame.Value.ToString(CultureInfo.InvariantCulture));
                if (rng.EndFrame.HasValue)
                    w.WriteAttributeString("EndFrame", rng.EndFrame.Value.ToString(CultureInfo.InvariantCulture));
                if (rng.StartExclusive)
                    w.WriteAttributeString("StartExclusive", "true");
                w.WriteAttributeString("FrameVar", rng.FrameVar);
                foreach (ActionBlock child in rng.Body) WriteActionBlock(w, child);
                WriteBlockFooter(w, block);
                break;

            case IfConditionBlock ifb:
                WriteBlockHeader(w, "IfCondition", block);
                w.WriteAttributeString("Condition", ifb.Condition);
                w.WriteStartElement("IfCondition.Then", Ns);
                foreach (ActionBlock child in ifb.ThenBody) WriteActionBlock(w, child);
                w.WriteEndElement();
                foreach (ElseIfBranch br in ifb.ElseIfBranches)
                {
                    w.WriteStartElement("IfCondition.ElseIf", Ns);
                    w.WriteAttributeString("Condition", br.Condition);
                    foreach (ActionBlock child in br.Body) WriteActionBlock(w, child);
                    w.WriteEndElement();
                }
                if (ifb.ElseBody.Count > 0)
                {
                    w.WriteStartElement("IfCondition.Else", Ns);
                    foreach (ActionBlock child in ifb.ElseBody) WriteActionBlock(w, child);
                    w.WriteEndElement();
                }
                WriteBlockFooter(w, block);
                break;

            case ForLoopBlock fl:
                WriteBlockHeader(w, "ForLoop", block);
                w.WriteAttributeString("IteratorVar", fl.IteratorVar);
                w.WriteAttributeString("StartExpr", fl.StartExpr);
                w.WriteAttributeString("EndExpr", fl.EndExpr);
                if (!string.IsNullOrWhiteSpace(fl.StepExpr))
                    w.WriteAttributeString("StepExpr", fl.StepExpr);
                foreach (ActionBlock child in fl.Body) WriteActionBlock(w, child);
                WriteBlockFooter(w, block);
                break;

            case LerpPartWindowBlock lp:
                WriteBlockHeader(w, "LerpPartWindow", block);
                w.WriteAttributeString("Target", lp.Target);
                w.WriteAttributeString("PartName", lp.PartName);
                w.WriteAttributeString("X0", lp.X0);
                w.WriteAttributeString("Y0", lp.Y0);
                w.WriteAttributeString("R0", lp.R0);
                w.WriteAttributeString("X1", lp.X1);
                w.WriteAttributeString("Y1", lp.Y1);
                w.WriteAttributeString("R1", lp.R1);
                w.WriteAttributeString("TExpr", lp.TExpr);
                WriteBlockFooter(w, block);
                break;

            case SetPartOffsetBlock spo:
                WriteBlockHeader(w, "SetPartOffset", block);
                w.WriteAttributeString("Target", spo.Target);
                w.WriteAttributeString("PartName", spo.PartName);
                w.WriteAttributeString("X", spo.X);
                w.WriteAttributeString("Y", spo.Y);
                w.WriteAttributeString("Rotation", spo.Rotation);
                WriteBlockFooter(w, block);
                break;

            case SetPartVisibleBlock spv:
                WriteBlockHeader(w, "SetPartVisible", block);
                w.WriteAttributeString("Target", spv.Target);
                w.WriteAttributeString("PartName", spv.PartName);
                w.WriteAttributeString("VisibleExpr", spv.VisibleExpr);
                WriteBlockFooter(w, block);
                break;

            case SetShaderUniformBlock ssu:
                WriteBlockHeader(w, "SetShaderUniform", block);
                w.WriteAttributeString("Target", ssu.Target);
                w.WriteAttributeString("Method", ssu.Method);
                if (!string.IsNullOrEmpty(ssu.PartName))
                    w.WriteAttributeString("PartName", ssu.PartName);
                w.WriteAttributeString("UniformName", ssu.UniformName);
                foreach (string v in ssu.Values)
                {
                    w.WriteStartElement("Arg", Ns);
                    w.WriteAttributeString("Value", v);
                    w.WriteEndElement();
                }
                WriteBlockFooter(w, block);
                break;

            case SpawnAfterimageBlock sai:
                WriteBlockHeader(w, "SpawnAfterimage", block);
                w.WriteAttributeString("Target", sai.Target);
                foreach (string a in sai.Args)
                {
                    w.WriteStartElement("Arg", Ns);
                    w.WriteAttributeString("Value", a);
                    w.WriteEndElement();
                }
                WriteBlockFooter(w, block);
                break;

            case SetVelocityBlock sv:
                WriteBlockHeader(w, "SetVelocity", block);
                w.WriteAttributeString("Target", sv.Target);
                w.WriteAttributeString("Vx", sv.Vx);
                w.WriteAttributeString("Vy", sv.Vy);
                WriteBlockFooter(w, block);
                break;

            case TranslateBlock tr:
                WriteBlockHeader(w, "Translate", block);
                w.WriteAttributeString("Target", tr.Target);
                w.WriteAttributeString("Dx", tr.Dx);
                w.WriteAttributeString("Dy", tr.Dy);
                WriteBlockFooter(w, block);
                break;

            case TeleportCleanBlock tc:
                WriteBlockHeader(w, "TeleportClean", block);
                w.WriteAttributeString("Target", tc.Target);
                w.WriteAttributeString("X", tc.X);
                w.WriteAttributeString("Y", tc.Y);
                if (tc.ZeroVelocity)
                    w.WriteAttributeString("ZeroVelocity", "true");
                WriteBlockFooter(w, block);
                break;

            case SetCustomDataBlock scd:
                WriteBlockHeader(w, "SetCustomData", block);
                w.WriteAttributeString("Target", scd.Target);
                w.WriteAttributeString("Key", scd.Key);
                w.WriteAttributeString("ValueExpr", scd.ValueExpr);
                WriteBlockFooter(w, block);
                break;

            case ApplyHitForceBlock ahf:
                WriteBlockHeader(w, "ApplyHitForce", block);
                w.WriteAttributeString("Attacker", ahf.Attacker);
                w.WriteAttributeString("Defender", ahf.Defender);
                w.WriteAttributeString("Damage", ahf.Damage);
                w.WriteAttributeString("HitStun", ahf.HitStun);
                w.WriteAttributeString("KnockbackPct", ahf.KnockbackPct);
                if (!string.IsNullOrWhiteSpace(ahf.VerticalBoostPct))
                    w.WriteAttributeString("VerticalBoostPct", ahf.VerticalBoostPct);
                WriteBlockFooter(w, block);
                break;

            case ApplyLaunchForceBlock alf:
                WriteBlockHeader(w, "ApplyLaunchForce", block);
                w.WriteAttributeString("Attacker", alf.Attacker);
                w.WriteAttributeString("Defender", alf.Defender);
                w.WriteAttributeString("Damage", alf.Damage);
                w.WriteAttributeString("HitStun", alf.HitStun);
                w.WriteAttributeString("HorizontalPct", alf.HorizontalPct);
                w.WriteAttributeString("VerticalPct", alf.VerticalPct);
                WriteBlockFooter(w, block);
                break;

            case SetHitboxBlock shb:
                WriteBlockHeader(w, "SetHitbox", block);
                w.WriteAttributeString("SkillExpr", shb.SkillExpr);
                w.WriteAttributeString("XOffsetPct", shb.XOffsetPct);
                w.WriteAttributeString("YOffsetPct", shb.YOffsetPct);
                w.WriteAttributeString("WidthPct", shb.WidthPct);
                w.WriteAttributeString("HeightPct", shb.HeightPct);
                WriteBlockFooter(w, block);
                break;

            case SetHitstopBlock shs:
                WriteBlockHeader(w, "SetHitstop", block);
                w.WriteAttributeString("Frames", shs.Frames);
                WriteBlockFooter(w, block);
                break;

            case SpawnProjectileBlock sp:
                WriteBlockHeader(w, "SpawnProjectile", block);
                w.WriteAttributeString("Owner", sp.Owner);
                if (!string.IsNullOrWhiteSpace(sp.AssignToVar))
                {
                    w.WriteAttributeString("AssignToVar", sp.AssignToVar);
                    if (sp.IsLocalAssign) w.WriteAttributeString("IsLocalAssign", "true");
                }
                if (!string.IsNullOrWhiteSpace(sp.TrajectoryPresetExpr))
                    w.WriteAttributeString("TrajectoryPresetExpr", sp.TrajectoryPresetExpr);
                if (sp.Trajectory.Count > 0)
                {
                    w.WriteAttributeString("TrajectoryProjParam", sp.TrajectoryProjParam);
                    w.WriteAttributeString("TrajectoryDtParam", sp.TrajectoryDtParam);
                }
                if (sp.OnHit.Count > 0)
                    w.WriteAttributeString("OnHitProjParam", sp.OnHitProjParam);

                if (sp.ConfigFields.Count > 0)
                {
                    w.WriteStartElement("SpawnProjectile.Config", Ns);
                    foreach (string k in SortedKeys(sp.ConfigFields.Keys))
                    {
                        w.WriteStartElement("Field", Ns);
                        w.WriteAttributeString("Key", k);
                        w.WriteAttributeString("Value", sp.ConfigFields[k]);
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }

                WriteCallbackSection(w, "SpawnProjectile.Trajectory", sp.Trajectory);
                WriteCallbackSection(w, "SpawnProjectile.OnHit", sp.OnHit);
                WriteBlockFooter(w, block);
                break;

            case SpawnVFXBlock vfx:
                WriteBlockHeader(w, "SpawnVFX", block);
                w.WriteAttributeString("Owner", vfx.Owner);
                foreach (string k in SortedKeys(vfx.ConfigFields.Keys))
                {
                    w.WriteStartElement("Field", Ns);
                    w.WriteAttributeString("Key", k);
                    w.WriteAttributeString("Value", vfx.ConfigFields[k]);
                    w.WriteEndElement();
                }
                WriteBlockFooter(w, block);
                break;

            case PlaySkillSfxBlock sfx:
                WriteBlockHeader(w, "PlaySkillSfx", block);
                w.WriteAttributeString("Owner", sfx.Owner);
                w.WriteAttributeString("SfxKey", sfx.SfxKey);
                if (sfx.IsRawExpression)
                    w.WriteAttributeString("IsRawExpression", "true");
                foreach (string k in SortedKeys(sfx.Overrides.Keys))
                {
                    w.WriteStartElement("Override", Ns);
                    w.WriteAttributeString("Key", k);
                    w.WriteAttributeString("Value", sfx.Overrides[k]);
                    w.WriteEndElement();
                }
                WriteBlockFooter(w, block);
                break;

            case CameraOrPostFXBlock cam:
                WriteBlockHeader(w, "CameraOrPostFX", block);
                w.WriteAttributeString("FunctionName", cam.FunctionName);
                foreach (string a in cam.Args)
                {
                    w.WriteStartElement("Arg", Ns);
                    w.WriteAttributeString("Value", a);
                    w.WriteEndElement();
                }
                WriteBlockFooter(w, block);
                break;

            case RawLuaBlock raw:
                WriteBlockHeader(w, "RawLuaBlock", block);
                w.WriteAttributeString("StartLine", raw.StartLine.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("EndLine", raw.EndLine.ToString(CultureInfo.InvariantCulture));
                WriteTextOrCData(w, raw.Source.Replace("\r\n", "\n", StringComparison.Ordinal));
                WriteBlockFooter(w, block);
                break;

            default:
                throw new NotSupportedException($"Unsupported ActionBlock type: {block.GetType().Name}");
        }
    }
}
