using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace TwoDFighting.Tokens;

public sealed class AvaloniaXmlToIrDeserializer
{
    public CharacterIr Deserialize(string axml)
    {
        if (string.IsNullOrWhiteSpace(axml))
            throw new FormatException("AvaloniaXML input is empty.");

        XDocument doc;
        try
        {
            doc = XDocument.Parse(axml, LoadOptions.PreserveWhitespace);
        }
        catch (Exception ex)
        {
            throw new FormatException($"Malformed AvaloniaXML: {ex.Message}", ex);
        }

        XElement? root = doc.Root;
        if (root == null || root.Name.LocalName != "CharacterIr")
            throw new FormatException("Root XML element must be <CharacterIr>.");

        var ir = new CharacterIr
        {
            Name = Attr(root, "Name") ?? "Fighter"
        };

        foreach (XElement child in root.Elements())
        {
            switch (child.Name.LocalName)
            {
                case "CharacterIr.Description":
                    ir.Description = child.Value.Replace("\r\n", "\n", StringComparison.Ordinal);
                    break;

                case "CharacterIr.Constants":
                    foreach (XElement cEl in child.Elements())
                    {
                        if (cEl.Name.LocalName != "Constant") continue;
                        string key = RequireKeyAttr(cEl);
                        ir.Constants[key] = ParseDoubleAttr(cEl, "Value");
                    }
                    break;

                case "CharacterIr.SfxBank":
                    foreach (XElement sEl in child.Elements())
                    {
                        if (sEl.Name.LocalName != "SfxDef") continue;
                        string key = RequireKeyAttr(sEl);
                        ir.SfxBank[key] = new SfxDef
                        {
                            Sound = Attr(sEl, "Sound") ?? "",
                            Pitch = OptDoubleAttr(sEl, "Pitch", 1.0),
                            Volume = OptDoubleAttr(sEl, "Volume", 0.85),
                            PitchJitter = NullableDoubleAttr(sEl, "PitchJitter"),
                            VolumeJitter = NullableDoubleAttr(sEl, "VolumeJitter"),
                            DuckWorld = NullableDoubleAttr(sEl, "DuckWorld"),
                            DuckFrames = NullableIntAttr(sEl, "DuckFrames"),
                            DuckRecovery = NullableDoubleAttr(sEl, "DuckRecovery")
                        };
                    }
                    break;

                case "CharacterIr.Prelude":
                    foreach (XElement pEl in child.Elements())
                    {
                        ActionBlock block = AvaloniaXmlBlockReader.ParseActionBlock(pEl);
                        if (block is RawLuaBlock raw)
                            ir.PreludeBlocks.Add(raw);
                        else
                            throw new FormatException($"<CharacterIr.Prelude> only supports RawLuaBlock elements, found {block.Type}.");
                    }
                    break;

                case "CharacterIr.Physics":
                    ir.Physics = new PhysicsIr
                    {
                        WidthPct = OptDoubleAttr(child, "WidthPct", 0.05),
                        HeightPct = OptDoubleAttr(child, "HeightPct", 0.20),
                        WalkSpeedPct = OptDoubleAttr(child, "WalkSpeedPct", 0.25),
                        JumpForcePct = OptDoubleAttr(child, "JumpForcePct", -0.65),
                        GravityPct = OptDoubleAttr(child, "GravityPct", 1.40),
                        Friction = OptDoubleAttr(child, "Friction", 0.85)
                    };
                    break;

                case "CharacterIr.Rendering":
                    ParseRendering(child, ir);
                    break;

                case "CharacterIr.Animations":
                    ParseAnimations(child, ir);
                    break;

                case "CharacterIr.OnPassive":
                    foreach (XElement bEl in child.Elements())
                        ir.OnPassive.Add(AvaloniaXmlBlockReader.ParseActionBlock(bEl));
                    break;

                case "CharacterIr.Skills":
                    ParseSkills(child, ir);
                    break;

                default:
                    throw new FormatException($"Unknown CharacterIr element <{child.Name.LocalName}>.");
            }
        }

        return ir;
    }

    private static void ParseRendering(XElement rEl, CharacterIr ir)
    {
        var r = ir.Rendering;
        r.FrameWidth = OptIntAttr(rEl, "FrameWidth", 128);
        r.FrameHeight = OptIntAttr(rEl, "FrameHeight", 128);
        r.DrawOffsetXPct = OptDoubleAttr(rEl, "DrawOffsetXPct", 0.0);
        r.DrawOffsetYPct = OptDoubleAttr(rEl, "DrawOffsetYPct", 0.0);
        r.SpriteSheet = Attr(rEl, "SpriteSheet");
        r.Shader = Attr(rEl, "Shader");
        r.BodyColor = ParseOptColor(Attr(rEl, "BodyColor"));
        r.BodyColorExpr = Attr(rEl, "BodyColorExpr");

        foreach (XElement sub in rEl.Elements())
        {
            if (sub.Name.LocalName != "CharacterIr.Rendering.Parts") continue;
            foreach (XElement pEl in sub.Elements())
            {
                if (pEl.Name.LocalName != "Part") continue;
                string key = RequireKeyAttr(pEl);
                r.Parts[key] = new PartIr
                {
                    Name = key,
                    SpriteSheet = Attr(pEl, "SpriteSheet"),
                    Shader = Attr(pEl, "Shader"),
                    ZOrder = OptIntAttr(pEl, "ZOrder", 0),
                    Visible = OptBoolAttr(pEl, "Visible", true),
                    OffsetXPct = OptDoubleAttr(pEl, "OffsetXPct", 0.0),
                    OffsetYPct = OptDoubleAttr(pEl, "OffsetYPct", 0.0),
                    WidthPct = OptDoubleAttr(pEl, "WidthPct", 1.0),
                    HeightPct = OptDoubleAttr(pEl, "HeightPct", 1.0),
                    RotationDeg = OptDoubleAttr(pEl, "RotationDeg", 0.0),
                    IsSocket = OptBoolAttr(pEl, "IsSocket", false),
                    Additive = OptBoolAttr(pEl, "Additive", false),
                    PortalMode = OptBoolAttr(pEl, "PortalMode", false),
                    IsAtlas = OptBoolAttr(pEl, "IsAtlas", false),
                    Color = ParseOptColor(Attr(pEl, "Color")),
                    ColorExpr = Attr(pEl, "ColorExpr"),
                    SecondaryColor = ParseOptColor(Attr(pEl, "SecondaryColor")),
                    SecondaryColorExpr = Attr(pEl, "SecondaryColorExpr"),
                    GlowColor = ParseOptColor(Attr(pEl, "GlowColor")),
                    GlowColorExpr = Attr(pEl, "GlowColorExpr")
                };
            }
        }
    }

    private static void ParseAnimations(XElement animsEl, CharacterIr ir)
    {
        foreach (XElement cEl in animsEl.Elements())
        {
            if (cEl.Name.LocalName != "AnimationClip") continue;
            string key = RequireKeyAttr(cEl);
            var clip = new AnimationClipIr
            {
                Name = key,
                StartFrame = NullableIntAttr(cEl, "StartFrame"),
                FrameCount = NullableIntAttr(cEl, "FrameCount"),
                Speed = NullableDoubleAttr(cEl, "Speed")
            };

            foreach (XElement kEl in cEl.Elements())
            {
                if (kEl.Name.LocalName != "Keyframe") continue;
                clip.Keyframes.Add(new KeyframeIr
                {
                    AtlasFrame = OptIntAttr(kEl, "AtlasFrame", 0),
                    HoldTicks = OptIntAttr(kEl, "HoldTicks", 4),
                    SpawnAfterimage = OptBoolAttr(kEl, "SpawnAfterimage", false),
                    WeaponOffsetX = OptDoubleAttr(kEl, "WeaponOffsetX", 0.0),
                    WeaponOffsetY = OptDoubleAttr(kEl, "WeaponOffsetY", 0.0),
                    WeaponAngleDeg = OptDoubleAttr(kEl, "WeaponAngleDeg", 0.0)
                });
            }

            ir.Animations[key] = clip;
        }
    }

    private static void ParseSkills(XElement skillsEl, CharacterIr ir)
    {
        foreach (XElement sEl in skillsEl.Elements())
        {
            if (sEl.Name.LocalName != "Skill") continue;
            string key = RequireKeyAttr(sEl);
            var s = new SkillIr
            {
                Name = key,
                InputTrigger = Attr(sEl, "InputTrigger") ?? "",
                Animation = Attr(sEl, "Animation") ?? key,
                Damage = OptIntAttr(sEl, "Damage", 10),
                AttackHeight = Attr(sEl, "AttackHeight") ?? "mid",
                StartupFrames = OptIntAttr(sEl, "StartupFrames", 0),
                ActiveFrames = OptIntAttr(sEl, "ActiveFrames", 0),
                RecoveryFrames = OptIntAttr(sEl, "RecoveryFrames", 0),
                IsHyperFrames = OptBoolAttr(sEl, "IsHyperFrames", false),
                HyperStartFrame = OptIntAttr(sEl, "HyperStartFrame", 0),
                HyperFrames = OptIntAttr(sEl, "HyperFrames", 0),
                HitStun = OptDoubleAttr(sEl, "HitStun", 0.25),
                CooldownTime = OptDoubleAttr(sEl, "CooldownTime", 0.0),
                IsBlockBreak = OptBoolAttr(sEl, "IsBlockBreak", false),
                IsCounter = OptBoolAttr(sEl, "IsCounter", false),
                IsCustomLogic = OptBoolAttr(sEl, "IsCustomLogic", false)
            };

            foreach (XElement sub in sEl.Elements())
            {
                switch (sub.Name.LocalName)
                {
                    case "Skill.Hitbox":
                        s.Hitbox = new HitboxIr
                        {
                            XOffsetPct = OptDoubleAttr(sub, "XOffsetPct", 0.0),
                            YOffsetPct = OptDoubleAttr(sub, "YOffsetPct", 0.0),
                            WidthPct = OptDoubleAttr(sub, "WidthPct", 0.2),
                            HeightPct = OptDoubleAttr(sub, "HeightPct", 0.2)
                        };
                        break;
                    case "Skill.OnCustomLogic":
                        foreach (XElement b in sub.Elements()) s.OnCustomLogic.Add(AvaloniaXmlBlockReader.ParseActionBlock(b));
                        break;
                    case "Skill.OnHit":
                        foreach (XElement b in sub.Elements()) s.OnHit.Add(AvaloniaXmlBlockReader.ParseActionBlock(b));
                        break;
                    case "Skill.OnCounter":
                        foreach (XElement b in sub.Elements()) s.OnCounter.Add(AvaloniaXmlBlockReader.ParseActionBlock(b));
                        break;
                    case "Skill.OnBlockBreak":
                        foreach (XElement b in sub.Elements()) s.OnBlockBreak.Add(AvaloniaXmlBlockReader.ParseActionBlock(b));
                        break;
                }
            }

            ir.Skills[key] = s;
        }
    }

    internal static string? Attr(XElement el, string name) => el.Attribute(name)?.Value;

    internal static string RequireAttr(XElement el, string name) =>
        el.Attribute(name)?.Value ?? throw new FormatException($"Missing required attribute '{name}' on <{el.Name.LocalName}>.");

    private static string RequireKeyAttr(XElement el)
    {
        XName xKey = XName.Get("Key", IrToAvaloniaXmlSerializer.XamlNamespace);
        return el.Attribute(xKey)?.Value ?? el.Attribute("Key")?.Value
            ?? throw new FormatException($"Missing x:Key or Key attribute on <{el.Name.LocalName}>.");
    }

    private static double ParseDoubleAttr(XElement el, string name)
    {
        string raw = RequireAttr(el, name);
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
            throw new FormatException($"Invalid number '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    private static double OptDoubleAttr(XElement el, string name, double fallback)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
            throw new FormatException($"Invalid number '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    private static double? NullableDoubleAttr(XElement el, string name)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
            throw new FormatException($"Invalid number '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    internal static int ParseIntAttr(XElement el, string name)
    {
        string raw = RequireAttr(el, name);
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new FormatException($"Invalid integer '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    internal static int OptIntAttr(XElement el, string name, int fallback)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new FormatException($"Invalid integer '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    internal static int? NullableIntAttr(XElement el, string name)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new FormatException($"Invalid integer '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    internal static bool OptBoolAttr(XElement el, string name, bool fallback)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (bool.TryParse(raw, out bool val)) return val;
        throw new FormatException($"Invalid boolean '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
    }

    private static RgbColorIr? ParseOptColor(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string[] parts = raw.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) ||
            !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int g) ||
            !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int b))
        {
            throw new FormatException($"Invalid RGB color '{raw}'. Expected 'R,G,B'.");
        }
        return new RgbColorIr(r, g, b);
    }
}
