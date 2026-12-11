using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace TwoDFighting.Tokens;

public sealed class IrToAvaloniaXmlSerializer
{
    public const string DefaultNamespace = "https://2dfighting.local/schemas/character-ir";
    public const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    public string Serialize(CharacterIr ir)
    {
        ArgumentNullException.ThrowIfNull(ir);

        var settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace,
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            OmitXmlDeclaration = false
        };

        using var ms = new MemoryStream();
        using (var w = XmlWriter.Create(ms, settings))
        {
            w.WriteStartDocument();
            w.WriteStartElement("CharacterIr", DefaultNamespace);
            w.WriteAttributeString("xmlns", "x", null, XamlNamespace);
            w.WriteAttributeString("Name", ir.Name);

            w.WriteStartElement("CharacterIr.Description", DefaultNamespace);
            WriteTextOrCData(w, ir.Description.Replace("\r\n", "\n", StringComparison.Ordinal));
            w.WriteEndElement();

            if (ir.Constants.Count > 0)
            {
                w.WriteStartElement("CharacterIr.Constants", DefaultNamespace);
                foreach (string key in SortedKeys(ir.Constants.Keys))
                {
                    w.WriteStartElement("Constant", DefaultNamespace);
                    w.WriteAttributeString("x", "Key", XamlNamespace, key);
                    w.WriteAttributeString("Value", FormatNum(ir.Constants[key]));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }

            if (ir.SfxBank.Count > 0)
            {
                w.WriteStartElement("CharacterIr.SfxBank", DefaultNamespace);
                foreach (string key in SortedKeys(ir.SfxBank.Keys))
                {
                    SfxDef sfx = ir.SfxBank[key];
                    w.WriteStartElement("SfxDef", DefaultNamespace);
                    w.WriteAttributeString("x", "Key", XamlNamespace, key);
                    w.WriteAttributeString("Sound", sfx.Sound);
                    w.WriteAttributeString("Pitch", FormatNum(sfx.Pitch));
                    w.WriteAttributeString("Volume", FormatNum(sfx.Volume));
                    if (sfx.PitchJitter.HasValue)
                        w.WriteAttributeString("PitchJitter", FormatNum(sfx.PitchJitter.Value));
                    if (sfx.VolumeJitter.HasValue)
                        w.WriteAttributeString("VolumeJitter", FormatNum(sfx.VolumeJitter.Value));
                    if (sfx.DuckWorld.HasValue)
                        w.WriteAttributeString("DuckWorld", FormatNum(sfx.DuckWorld.Value));
                    if (sfx.DuckFrames.HasValue)
                        w.WriteAttributeString("DuckFrames", sfx.DuckFrames.Value.ToString(CultureInfo.InvariantCulture));
                    if (sfx.DuckRecovery.HasValue)
                        w.WriteAttributeString("DuckRecovery", FormatNum(sfx.DuckRecovery.Value));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }

            if (ir.PreludeBlocks.Count > 0)
            {
                w.WriteStartElement("CharacterIr.Prelude", DefaultNamespace);
                foreach (RawLuaBlock pre in ir.PreludeBlocks)
                {
                    WriteActionBlock(w, pre);
                }
                w.WriteEndElement();
            }

            WritePhysics(w, ir.Physics);
            WriteRendering(w, ir.Rendering);
            WriteAnimations(w, ir.Animations);

            if (ir.OnPassive.Count > 0)
            {
                w.WriteStartElement("CharacterIr.OnPassive", DefaultNamespace);
                foreach (ActionBlock b in ir.OnPassive)
                    WriteActionBlock(w, b);
                w.WriteEndElement();
            }

            WriteSkills(w, ir.Skills);

            w.WriteEndElement();
            w.WriteEndDocument();
        }

        return Encoding.UTF8.GetString(ms.ToArray()).Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    private static void WritePhysics(XmlWriter w, PhysicsIr p)
    {
        w.WriteStartElement("CharacterIr.Physics", DefaultNamespace);
        w.WriteAttributeString("WidthPct", FormatNum(p.WidthPct));
        w.WriteAttributeString("HeightPct", FormatNum(p.HeightPct));
        w.WriteAttributeString("WalkSpeedPct", FormatNum(p.WalkSpeedPct));
        w.WriteAttributeString("JumpForcePct", FormatNum(p.JumpForcePct));
        w.WriteAttributeString("GravityPct", FormatNum(p.GravityPct));
        w.WriteAttributeString("Friction", FormatNum(p.Friction));
        w.WriteEndElement();
    }

    private static void WriteRendering(XmlWriter w, RenderingIr r)
    {
        w.WriteStartElement("CharacterIr.Rendering", DefaultNamespace);
        w.WriteAttributeString("FrameWidth", r.FrameWidth.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("FrameHeight", r.FrameHeight.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("DrawOffsetXPct", FormatNum(r.DrawOffsetXPct));
        w.WriteAttributeString("DrawOffsetYPct", FormatNum(r.DrawOffsetYPct));
        if (!string.IsNullOrEmpty(r.SpriteSheet))
            w.WriteAttributeString("SpriteSheet", r.SpriteSheet);
        if (!string.IsNullOrEmpty(r.Shader))
            w.WriteAttributeString("Shader", r.Shader);
        if (r.BodyColor != null)
            w.WriteAttributeString("BodyColor", FormatColor(r.BodyColor));
        if (!string.IsNullOrWhiteSpace(r.BodyColorExpr))
            w.WriteAttributeString("BodyColorExpr", r.BodyColorExpr);

        if (r.Parts.Count > 0)
        {
            w.WriteStartElement("CharacterIr.Rendering.Parts", DefaultNamespace);
            foreach (string key in SortedKeys(r.Parts.Keys))
            {
                PartIr part = r.Parts[key];
                w.WriteStartElement("Part", DefaultNamespace);
                w.WriteAttributeString("x", "Key", XamlNamespace, key);
                if (!string.IsNullOrEmpty(part.SpriteSheet))
                    w.WriteAttributeString("SpriteSheet", part.SpriteSheet);
                if (!string.IsNullOrEmpty(part.Shader))
                    w.WriteAttributeString("Shader", part.Shader);
                w.WriteAttributeString("ZOrder", part.ZOrder.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("Visible", part.Visible ? "true" : "false");
                w.WriteAttributeString("OffsetXPct", FormatNum(part.OffsetXPct));
                w.WriteAttributeString("OffsetYPct", FormatNum(part.OffsetYPct));
                w.WriteAttributeString("WidthPct", FormatNum(part.WidthPct));
                w.WriteAttributeString("HeightPct", FormatNum(part.HeightPct));
                w.WriteAttributeString("RotationDeg", FormatNum(part.RotationDeg));
                if (part.IsSocket) w.WriteAttributeString("IsSocket", "true");
                if (part.Additive) w.WriteAttributeString("Additive", "true");
                if (part.PortalMode) w.WriteAttributeString("PortalMode", "true");
                if (part.IsAtlas) w.WriteAttributeString("IsAtlas", "true");
                if (part.Color != null) w.WriteAttributeString("Color", FormatColor(part.Color));
                if (!string.IsNullOrWhiteSpace(part.ColorExpr)) w.WriteAttributeString("ColorExpr", part.ColorExpr);
                if (part.SecondaryColor != null) w.WriteAttributeString("SecondaryColor", FormatColor(part.SecondaryColor));
                if (!string.IsNullOrWhiteSpace(part.SecondaryColorExpr)) w.WriteAttributeString("SecondaryColorExpr", part.SecondaryColorExpr);
                if (part.GlowColor != null) w.WriteAttributeString("GlowColor", FormatColor(part.GlowColor));
                if (!string.IsNullOrWhiteSpace(part.GlowColorExpr)) w.WriteAttributeString("GlowColorExpr", part.GlowColorExpr);
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static void WriteAnimations(XmlWriter w, Dictionary<string, AnimationClipIr> animations)
    {
        w.WriteStartElement("CharacterIr.Animations", DefaultNamespace);
        foreach (string key in SortedKeys(animations.Keys))
        {
            AnimationClipIr clip = animations[key];
            w.WriteStartElement("AnimationClip", DefaultNamespace);
            w.WriteAttributeString("x", "Key", XamlNamespace, key);
            if (clip.StartFrame.HasValue)
                w.WriteAttributeString("StartFrame", clip.StartFrame.Value.ToString(CultureInfo.InvariantCulture));
            if (clip.FrameCount.HasValue)
                w.WriteAttributeString("FrameCount", clip.FrameCount.Value.ToString(CultureInfo.InvariantCulture));
            if (clip.Speed.HasValue)
                w.WriteAttributeString("Speed", FormatNum(clip.Speed.Value));

            foreach (KeyframeIr kf in clip.Keyframes)
            {
                w.WriteStartElement("Keyframe", DefaultNamespace);
                w.WriteAttributeString("AtlasFrame", kf.AtlasFrame.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("HoldTicks", kf.HoldTicks.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("SpawnAfterimage", kf.SpawnAfterimage ? "true" : "false");
                w.WriteAttributeString("WeaponOffsetX", FormatNum(kf.WeaponOffsetX));
                w.WriteAttributeString("WeaponOffsetY", FormatNum(kf.WeaponOffsetY));
                w.WriteAttributeString("WeaponAngleDeg", FormatNum(kf.WeaponAngleDeg));
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static void WriteSkills(XmlWriter w, Dictionary<string, SkillIr> skills)
    {
        w.WriteStartElement("CharacterIr.Skills", DefaultNamespace);
        foreach (string key in SortedKeys(skills.Keys))
        {
            SkillIr s = skills[key];
            w.WriteStartElement("Skill", DefaultNamespace);
            w.WriteAttributeString("x", "Key", XamlNamespace, key);
            if (!string.IsNullOrEmpty(s.InputTrigger))
                w.WriteAttributeString("InputTrigger", s.InputTrigger);
            w.WriteAttributeString("Animation", s.Animation);
            w.WriteAttributeString("Damage", s.Damage.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("AttackHeight", s.AttackHeight);
            w.WriteAttributeString("StartupFrames", s.StartupFrames.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("ActiveFrames", s.ActiveFrames.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("RecoveryFrames", s.RecoveryFrames.ToString(CultureInfo.InvariantCulture));
            if (s.IsHyperFrames)
            {
                w.WriteAttributeString("IsHyperFrames", "true");
                w.WriteAttributeString("HyperStartFrame", s.HyperStartFrame.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("HyperFrames", s.HyperFrames.ToString(CultureInfo.InvariantCulture));
            }
            w.WriteAttributeString("HitStun", FormatNum(s.HitStun));
            w.WriteAttributeString("CooldownTime", FormatNum(s.CooldownTime));
            if (s.IsBlockBreak) w.WriteAttributeString("IsBlockBreak", "true");
            if (s.IsCounter) w.WriteAttributeString("IsCounter", "true");
            if (s.IsCustomLogic) w.WriteAttributeString("IsCustomLogic", "true");

            if (s.Hitbox != null)
            {
                w.WriteStartElement("Skill.Hitbox", DefaultNamespace);
                w.WriteAttributeString("XOffsetPct", FormatNum(s.Hitbox.XOffsetPct));
                w.WriteAttributeString("YOffsetPct", FormatNum(s.Hitbox.YOffsetPct));
                w.WriteAttributeString("WidthPct", FormatNum(s.Hitbox.WidthPct));
                w.WriteAttributeString("HeightPct", FormatNum(s.Hitbox.HeightPct));
                w.WriteEndElement();
            }

            WriteCallbackSection(w, "Skill.OnCustomLogic", s.OnCustomLogic);
            WriteCallbackSection(w, "Skill.OnHit", s.OnHit);
            WriteCallbackSection(w, "Skill.OnCounter", s.OnCounter);
            WriteCallbackSection(w, "Skill.OnBlockBreak", s.OnBlockBreak);

            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static void WriteCallbackSection(XmlWriter w, string elementName, List<ActionBlock> blocks)
    {
        if (blocks.Count == 0) return;
        w.WriteStartElement(elementName, DefaultNamespace);
        foreach (ActionBlock b in blocks)
            WriteActionBlock(w, b);
        w.WriteEndElement();
    }

    private static void WriteActionBlock(XmlWriter w, ActionBlock block)
    {
        switch (block)
        {
            case OnFrameEqualsBlock eq:
                w.WriteStartElement("OnFrameEquals", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.OnFrameEquals));
                w.WriteAttributeString("Frame", eq.Frame.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("FrameVar", eq.FrameVar);
                foreach (ActionBlock child in eq.Body) WriteActionBlock(w, child);
                w.WriteEndElement();
                break;

            case OnFrameRangeBlock rng:
                w.WriteStartElement("OnFrameRange", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.OnFrameRange));
                if (rng.StartFrame.HasValue)
                    w.WriteAttributeString("StartFrame", rng.StartFrame.Value.ToString(CultureInfo.InvariantCulture));
                if (rng.EndFrame.HasValue)
                    w.WriteAttributeString("EndFrame", rng.EndFrame.Value.ToString(CultureInfo.InvariantCulture));
                if (rng.StartExclusive)
                    w.WriteAttributeString("StartExclusive", "true");
                w.WriteAttributeString("FrameVar", rng.FrameVar);
                foreach (ActionBlock child in rng.Body) WriteActionBlock(w, child);
                w.WriteEndElement();
                break;

            case IfConditionBlock ifb:
                w.WriteStartElement("IfCondition", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.IfCondition));
                w.WriteAttributeString("Condition", ifb.Condition);
                w.WriteStartElement("IfCondition.Then", DefaultNamespace);
                foreach (ActionBlock child in ifb.ThenBody) WriteActionBlock(w, child);
                w.WriteEndElement();
                foreach (ElseIfBranch br in ifb.ElseIfBranches)
                {
                    w.WriteStartElement("IfCondition.ElseIf", DefaultNamespace);
                    w.WriteAttributeString("Condition", br.Condition);
                    foreach (ActionBlock child in br.Body) WriteActionBlock(w, child);
                    w.WriteEndElement();
                }
                if (ifb.ElseBody.Count > 0)
                {
                    w.WriteStartElement("IfCondition.Else", DefaultNamespace);
                    foreach (ActionBlock child in ifb.ElseBody) WriteActionBlock(w, child);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                break;

            case ForLoopBlock fl:
                w.WriteStartElement("ForLoop", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.ForLoop));
                w.WriteAttributeString("IteratorVar", fl.IteratorVar);
                w.WriteAttributeString("StartExpr", fl.StartExpr);
                w.WriteAttributeString("EndExpr", fl.EndExpr);
                if (!string.IsNullOrWhiteSpace(fl.StepExpr))
                    w.WriteAttributeString("StepExpr", fl.StepExpr);
                foreach (ActionBlock child in fl.Body) WriteActionBlock(w, child);
                w.WriteEndElement();
                break;

            case LerpPartWindowBlock lp:
                w.WriteStartElement("LerpPartWindow", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.LerpPartWindow));
                w.WriteAttributeString("Target", lp.Target);
                w.WriteAttributeString("PartName", lp.PartName);
                w.WriteAttributeString("X0", lp.X0);
                w.WriteAttributeString("Y0", lp.Y0);
                w.WriteAttributeString("R0", lp.R0);
                w.WriteAttributeString("X1", lp.X1);
                w.WriteAttributeString("Y1", lp.Y1);
                w.WriteAttributeString("R1", lp.R1);
                w.WriteAttributeString("TExpr", lp.TExpr);
                w.WriteEndElement();
                break;

            case SetPartOffsetBlock spo:
                w.WriteStartElement("SetPartOffset", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetPartOffset));
                w.WriteAttributeString("Target", spo.Target);
                w.WriteAttributeString("PartName", spo.PartName);
                w.WriteAttributeString("X", spo.X);
                w.WriteAttributeString("Y", spo.Y);
                w.WriteAttributeString("Rotation", spo.Rotation);
                w.WriteEndElement();
                break;

            case SetPartVisibleBlock spv:
                w.WriteStartElement("SetPartVisible", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetPartVisible));
                w.WriteAttributeString("Target", spv.Target);
                w.WriteAttributeString("PartName", spv.PartName);
                w.WriteAttributeString("VisibleExpr", spv.VisibleExpr);
                w.WriteEndElement();
                break;

            case SetShaderUniformBlock ssu:
                w.WriteStartElement("SetShaderUniform", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetShaderUniform));
                w.WriteAttributeString("Target", ssu.Target);
                w.WriteAttributeString("Method", ssu.Method);
                if (!string.IsNullOrEmpty(ssu.PartName))
                    w.WriteAttributeString("PartName", ssu.PartName);
                w.WriteAttributeString("UniformName", ssu.UniformName);
                foreach (string v in ssu.Values)
                {
                    w.WriteStartElement("Arg", DefaultNamespace);
                    w.WriteAttributeString("Value", v);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                break;

            case SpawnAfterimageBlock sai:
                w.WriteStartElement("SpawnAfterimage", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SpawnAfterimage));
                w.WriteAttributeString("Target", sai.Target);
                foreach (string a in sai.Args)
                {
                    w.WriteStartElement("Arg", DefaultNamespace);
                    w.WriteAttributeString("Value", a);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                break;

            case SetVelocityBlock sv:
                w.WriteStartElement("SetVelocity", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetVelocity));
                w.WriteAttributeString("Target", sv.Target);
                w.WriteAttributeString("Vx", sv.Vx);
                w.WriteAttributeString("Vy", sv.Vy);
                w.WriteEndElement();
                break;

            case TranslateBlock tr:
                w.WriteStartElement("Translate", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.Translate));
                w.WriteAttributeString("Target", tr.Target);
                w.WriteAttributeString("Dx", tr.Dx);
                w.WriteAttributeString("Dy", tr.Dy);
                w.WriteEndElement();
                break;

            case TeleportCleanBlock tc:
                w.WriteStartElement("TeleportClean", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.TeleportClean));
                w.WriteAttributeString("Target", tc.Target);
                w.WriteAttributeString("X", tc.X);
                w.WriteAttributeString("Y", tc.Y);
                if (tc.ZeroVelocity)
                    w.WriteAttributeString("ZeroVelocity", "true");
                w.WriteEndElement();
                break;

            case SetCustomDataBlock scd:
                w.WriteStartElement("SetCustomData", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetCustomData));
                w.WriteAttributeString("Target", scd.Target);
                w.WriteAttributeString("Key", scd.Key);
                w.WriteAttributeString("ValueExpr", scd.ValueExpr);
                w.WriteEndElement();
                break;

            case ApplyHitForceBlock ahf:
                w.WriteStartElement("ApplyHitForce", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.ApplyHitForce));
                w.WriteAttributeString("Attacker", ahf.Attacker);
                w.WriteAttributeString("Defender", ahf.Defender);
                w.WriteAttributeString("Damage", ahf.Damage);
                w.WriteAttributeString("HitStun", ahf.HitStun);
                w.WriteAttributeString("KnockbackPct", ahf.KnockbackPct);
                if (!string.IsNullOrWhiteSpace(ahf.VerticalBoostPct))
                    w.WriteAttributeString("VerticalBoostPct", ahf.VerticalBoostPct);
                w.WriteEndElement();
                break;

            case ApplyLaunchForceBlock alf:
                w.WriteStartElement("ApplyLaunchForce", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.ApplyLaunchForce));
                w.WriteAttributeString("Attacker", alf.Attacker);
                w.WriteAttributeString("Defender", alf.Defender);
                w.WriteAttributeString("Damage", alf.Damage);
                w.WriteAttributeString("HitStun", alf.HitStun);
                w.WriteAttributeString("HorizontalPct", alf.HorizontalPct);
                w.WriteAttributeString("VerticalPct", alf.VerticalPct);
                w.WriteEndElement();
                break;

            case SetHitboxBlock shb:
                w.WriteStartElement("SetHitbox", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetHitbox));
                w.WriteAttributeString("SkillExpr", shb.SkillExpr);
                w.WriteAttributeString("XOffsetPct", shb.XOffsetPct);
                w.WriteAttributeString("YOffsetPct", shb.YOffsetPct);
                w.WriteAttributeString("WidthPct", shb.WidthPct);
                w.WriteAttributeString("HeightPct", shb.HeightPct);
                w.WriteEndElement();
                break;

            case SetHitstopBlock shs:
                w.WriteStartElement("SetHitstop", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SetHitstop));
                w.WriteAttributeString("Frames", shs.Frames);
                w.WriteEndElement();
                break;

            case SpawnProjectileBlock sp:
                w.WriteStartElement("SpawnProjectile", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SpawnProjectile));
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
                    w.WriteStartElement("SpawnProjectile.Config", DefaultNamespace);
                    foreach (string k in SortedKeys(sp.ConfigFields.Keys))
                    {
                        w.WriteStartElement("Field", DefaultNamespace);
                        w.WriteAttributeString("Key", k);
                        w.WriteAttributeString("Value", sp.ConfigFields[k]);
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }

                WriteCallbackSection(w, "SpawnProjectile.Trajectory", sp.Trajectory);
                WriteCallbackSection(w, "SpawnProjectile.OnHit", sp.OnHit);
                w.WriteEndElement();
                break;

            case SpawnVFXBlock vfx:
                w.WriteStartElement("SpawnVFX", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.SpawnVFX));
                w.WriteAttributeString("Owner", vfx.Owner);
                foreach (string k in SortedKeys(vfx.ConfigFields.Keys))
                {
                    w.WriteStartElement("Field", DefaultNamespace);
                    w.WriteAttributeString("Key", k);
                    w.WriteAttributeString("Value", vfx.ConfigFields[k]);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                break;

            case PlaySkillSfxBlock sfx:
                w.WriteStartElement("PlaySkillSfx", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.PlaySkillSfx));
                w.WriteAttributeString("Owner", sfx.Owner);
                w.WriteAttributeString("SfxKey", sfx.SfxKey);
                if (sfx.IsRawExpression)
                    w.WriteAttributeString("IsRawExpression", "true");
                foreach (string k in SortedKeys(sfx.Overrides.Keys))
                {
                    w.WriteStartElement("Override", DefaultNamespace);
                    w.WriteAttributeString("Key", k);
                    w.WriteAttributeString("Value", sfx.Overrides[k]);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                break;

            case CameraOrPostFXBlock cam:
                w.WriteStartElement("CameraOrPostFX", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.CameraOrPostFX));
                w.WriteAttributeString("FunctionName", cam.FunctionName);
                foreach (string a in cam.Args)
                {
                    w.WriteStartElement("Arg", DefaultNamespace);
                    w.WriteAttributeString("Value", a);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                break;

            case RawLuaBlock raw:
                w.WriteStartElement("RawLuaBlock", DefaultNamespace);
                w.WriteAttributeString("BlockType", nameof(BlockType.RawLuaBlock));
                w.WriteAttributeString("StartLine", raw.StartLine.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("EndLine", raw.EndLine.ToString(CultureInfo.InvariantCulture));
                WriteTextOrCData(w, raw.Source.Replace("\r\n", "\n", StringComparison.Ordinal));
                w.WriteEndElement();
                break;

            default:
                throw new NotSupportedException($"Unsupported ActionBlock type: {block.GetType().Name}");
        }
    }

    private static void WriteTextOrCData(XmlWriter w, string text)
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

    private static string FormatColor(RgbColorIr c) =>
        $"{c.R.ToString(CultureInfo.InvariantCulture)},{c.G.ToString(CultureInfo.InvariantCulture)},{c.B.ToString(CultureInfo.InvariantCulture)}";

    private static string FormatNum(double v) =>
        (v == 0.0 ? 0.0 : v).ToString("G15", CultureInfo.InvariantCulture);

    private static List<string> SortedKeys(IEnumerable<string> keys)
    {
        var list = new List<string>(keys);
        list.Sort(StringComparer.Ordinal);
        return list;
    }
}
