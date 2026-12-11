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
        BlockIdAssigner.EnsureDeterministicIds(ir);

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
            AvaloniaXmlBlockWriter.WriteTextOrCData(w, ir.Description.Replace("\r\n", "\n", StringComparison.Ordinal));
            w.WriteEndElement();

            if (ir.Constants.Count > 0)
            {
                w.WriteStartElement("CharacterIr.Constants", DefaultNamespace);
                foreach (string key in AvaloniaXmlBlockWriter.SortedKeys(ir.Constants.Keys))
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
                foreach (string key in AvaloniaXmlBlockWriter.SortedKeys(ir.SfxBank.Keys))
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
                    AvaloniaXmlBlockWriter.WriteActionBlock(w, pre);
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
                    AvaloniaXmlBlockWriter.WriteActionBlock(w, b);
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
            foreach (string key in AvaloniaXmlBlockWriter.SortedKeys(r.Parts.Keys))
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
        foreach (string key in AvaloniaXmlBlockWriter.SortedKeys(animations.Keys))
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
        foreach (string key in AvaloniaXmlBlockWriter.SortedKeys(skills.Keys))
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

            AvaloniaXmlBlockWriter.WriteCallbackSection(w, "Skill.OnCustomLogic", s.OnCustomLogic);
            AvaloniaXmlBlockWriter.WriteCallbackSection(w, "Skill.OnHit", s.OnHit);
            AvaloniaXmlBlockWriter.WriteCallbackSection(w, "Skill.OnCounter", s.OnCounter);
            AvaloniaXmlBlockWriter.WriteCallbackSection(w, "Skill.OnBlockBreak", s.OnBlockBreak);

            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static string FormatColor(RgbColorIr c) =>
        $"{c.R.ToString(CultureInfo.InvariantCulture)},{c.G.ToString(CultureInfo.InvariantCulture)},{c.B.ToString(CultureInfo.InvariantCulture)}";

    private static string FormatNum(double v) =>
        (v == 0.0 ? 0.0 : v).ToString("G15", CultureInfo.InvariantCulture);
}
