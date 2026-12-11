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
                        ActionBlock block = ParseActionBlock(pEl);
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
                        ir.OnPassive.Add(ParseActionBlock(bEl));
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
                        foreach (XElement b in sub.Elements()) s.OnCustomLogic.Add(ParseActionBlock(b));
                        break;
                    case "Skill.OnHit":
                        foreach (XElement b in sub.Elements()) s.OnHit.Add(ParseActionBlock(b));
                        break;
                    case "Skill.OnCounter":
                        foreach (XElement b in sub.Elements()) s.OnCounter.Add(ParseActionBlock(b));
                        break;
                    case "Skill.OnBlockBreak":
                        foreach (XElement b in sub.Elements()) s.OnBlockBreak.Add(ParseActionBlock(b));
                        break;
                }
            }

            ir.Skills[key] = s;
        }
    }

    private static ActionBlock ParseActionBlock(XElement el)
    {
        string typeStr = Attr(el, "BlockType") ?? el.Name.LocalName;
        if (!Enum.TryParse<BlockType>(typeStr, ignoreCase: false, out BlockType bt))
            throw new FormatException($"Unknown BlockType '{typeStr}' on <{el.Name.LocalName}>.");

        switch (bt)
        {
            case BlockType.OnFrameEquals:
            {
                var b = new OnFrameEqualsBlock
                {
                    Frame = ParseIntAttr(el, "Frame"),
                    FrameVar = Attr(el, "FrameVar") ?? "f"
                };
                foreach (XElement child in el.Elements()) b.Body.Add(ParseActionBlock(child));
                return b;
            }

            case BlockType.OnFrameRange:
            {
                var b = new OnFrameRangeBlock
                {
                    StartFrame = NullableIntAttr(el, "StartFrame"),
                    EndFrame = NullableIntAttr(el, "EndFrame"),
                    StartExclusive = OptBoolAttr(el, "StartExclusive", false),
                    FrameVar = Attr(el, "FrameVar") ?? "f"
                };
                foreach (XElement child in el.Elements()) b.Body.Add(ParseActionBlock(child));
                return b;
            }

            case BlockType.IfCondition:
            {
                var b = new IfConditionBlock
                {
                    Condition = RequireAttr(el, "Condition")
                };
                foreach (XElement sub in el.Elements())
                {
                    switch (sub.Name.LocalName)
                    {
                        case "IfCondition.Then":
                            foreach (XElement c in sub.Elements()) b.ThenBody.Add(ParseActionBlock(c));
                            break;
                        case "IfCondition.ElseIf":
                        {
                            var brBody = new List<ActionBlock>();
                            foreach (XElement c in sub.Elements()) brBody.Add(ParseActionBlock(c));
                            b.ElseIfBranches.Add(new ElseIfBranch(RequireAttr(sub, "Condition"), brBody));
                            break;
                        }
                        case "IfCondition.Else":
                            foreach (XElement c in sub.Elements()) b.ElseBody.Add(ParseActionBlock(c));
                            break;
                        default:
                            b.ThenBody.Add(ParseActionBlock(sub));
                            break;
                    }
                }
                return b;
            }

            case BlockType.ForLoop:
            {
                var b = new ForLoopBlock
                {
                    IteratorVar = Attr(el, "IteratorVar") ?? "i",
                    StartExpr = Attr(el, "StartExpr") ?? "1",
                    EndExpr = Attr(el, "EndExpr") ?? "1",
                    StepExpr = Attr(el, "StepExpr")
                };
                foreach (XElement child in el.Elements()) b.Body.Add(ParseActionBlock(child));
                return b;
            }

            case BlockType.LerpPartWindow:
                return new LerpPartWindowBlock
                {
                    Target = Attr(el, "Target") ?? "character",
                    PartName = RequireAttr(el, "PartName"),
                    X0 = RequireAttr(el, "X0"),
                    Y0 = RequireAttr(el, "Y0"),
                    R0 = RequireAttr(el, "R0"),
                    X1 = RequireAttr(el, "X1"),
                    Y1 = RequireAttr(el, "Y1"),
                    R1 = RequireAttr(el, "R1"),
                    TExpr = RequireAttr(el, "TExpr")
                };

            case BlockType.SetPartOffset:
                return new SetPartOffsetBlock
                {
                    Target = Attr(el, "Target") ?? "character",
                    PartName = RequireAttr(el, "PartName"),
                    X = RequireAttr(el, "X"),
                    Y = RequireAttr(el, "Y"),
                    Rotation = RequireAttr(el, "Rotation")
                };

            case BlockType.SetPartVisible:
                return new SetPartVisibleBlock
                {
                    Target = Attr(el, "Target") ?? "character",
                    PartName = RequireAttr(el, "PartName"),
                    VisibleExpr = RequireAttr(el, "VisibleExpr")
                };

            case BlockType.SetShaderUniform:
            {
                var b = new SetShaderUniformBlock
                {
                    Target = Attr(el, "Target") ?? "character",
                    Method = Attr(el, "Method") ?? "SetShaderFloat",
                    PartName = Attr(el, "PartName"),
                    UniformName = RequireAttr(el, "UniformName")
                };
                foreach (XElement arg in el.Elements())
                    if (arg.Name.LocalName == "Arg") b.Values.Add(RequireAttr(arg, "Value"));
                return b;
            }

            case BlockType.SpawnAfterimage:
            {
                var b = new SpawnAfterimageBlock { Target = Attr(el, "Target") ?? "character" };
                foreach (XElement arg in el.Elements())
                    if (arg.Name.LocalName == "Arg") b.Args.Add(RequireAttr(arg, "Value"));
                return b;
            }

            case BlockType.SetVelocity:
                return new SetVelocityBlock
                {
                    Target = Attr(el, "Target") ?? "player",
                    Vx = RequireAttr(el, "Vx"),
                    Vy = RequireAttr(el, "Vy")
                };

            case BlockType.Translate:
                return new TranslateBlock
                {
                    Target = Attr(el, "Target") ?? "player",
                    Dx = RequireAttr(el, "Dx"),
                    Dy = RequireAttr(el, "Dy")
                };

            case BlockType.TeleportClean:
                return new TeleportCleanBlock
                {
                    Target = Attr(el, "Target") ?? "player",
                    X = RequireAttr(el, "X"),
                    Y = RequireAttr(el, "Y"),
                    ZeroVelocity = OptBoolAttr(el, "ZeroVelocity", false)
                };

            case BlockType.SetCustomData:
                return new SetCustomDataBlock
                {
                    Target = Attr(el, "Target") ?? "character",
                    Key = RequireAttr(el, "Key"),
                    ValueExpr = RequireAttr(el, "ValueExpr")
                };

            case BlockType.ApplyHitForce:
                return new ApplyHitForceBlock
                {
                    Attacker = Attr(el, "Attacker") ?? "player",
                    Defender = Attr(el, "Defender") ?? "target",
                    Damage = RequireAttr(el, "Damage"),
                    HitStun = RequireAttr(el, "HitStun"),
                    KnockbackPct = RequireAttr(el, "KnockbackPct"),
                    VerticalBoostPct = Attr(el, "VerticalBoostPct")
                };

            case BlockType.ApplyLaunchForce:
                return new ApplyLaunchForceBlock
                {
                    Attacker = Attr(el, "Attacker") ?? "player",
                    Defender = Attr(el, "Defender") ?? "target",
                    Damage = RequireAttr(el, "Damage"),
                    HitStun = RequireAttr(el, "HitStun"),
                    HorizontalPct = RequireAttr(el, "HorizontalPct"),
                    VerticalPct = RequireAttr(el, "VerticalPct")
                };

            case BlockType.SetHitbox:
                return new SetHitboxBlock
                {
                    SkillExpr = Attr(el, "SkillExpr") ?? "skill",
                    XOffsetPct = RequireAttr(el, "XOffsetPct"),
                    YOffsetPct = RequireAttr(el, "YOffsetPct"),
                    WidthPct = RequireAttr(el, "WidthPct"),
                    HeightPct = RequireAttr(el, "HeightPct")
                };

            case BlockType.SetHitstop:
                return new SetHitstopBlock { Frames = RequireAttr(el, "Frames") };

            case BlockType.SpawnProjectile:
            {
                var b = new SpawnProjectileBlock
                {
                    Owner = Attr(el, "Owner") ?? "player",
                    AssignToVar = Attr(el, "AssignToVar"),
                    IsLocalAssign = OptBoolAttr(el, "IsLocalAssign", false),
                    TrajectoryPresetExpr = Attr(el, "TrajectoryPresetExpr"),
                    TrajectoryProjParam = Attr(el, "TrajectoryProjParam") ?? "proj",
                    TrajectoryDtParam = Attr(el, "TrajectoryDtParam") ?? "dt",
                    OnHitProjParam = Attr(el, "OnHitProjParam") ?? "proj"
                };
                foreach (XElement sub in el.Elements())
                {
                    switch (sub.Name.LocalName)
                    {
                        case "SpawnProjectile.Config":
                            foreach (XElement fEl in sub.Elements())
                                if (fEl.Name.LocalName == "Field")
                                    b.ConfigFields[RequireAttr(fEl, "Key")] = RequireAttr(fEl, "Value");
                            break;
                        case "SpawnProjectile.Trajectory":
                            foreach (XElement child in sub.Elements()) b.Trajectory.Add(ParseActionBlock(child));
                            break;
                        case "SpawnProjectile.OnHit":
                            foreach (XElement child in sub.Elements()) b.OnHit.Add(ParseActionBlock(child));
                            break;
                    }
                }
                return b;
            }

            case BlockType.SpawnVFX:
            {
                var b = new SpawnVFXBlock { Owner = Attr(el, "Owner") ?? "player" };
                foreach (XElement fEl in el.Elements())
                    if (fEl.Name.LocalName == "Field")
                        b.ConfigFields[RequireAttr(fEl, "Key")] = RequireAttr(fEl, "Value");
                return b;
            }

            case BlockType.PlaySkillSfx:
            {
                var b = new PlaySkillSfxBlock
                {
                    Owner = Attr(el, "Owner") ?? "player",
                    SfxKey = RequireAttr(el, "SfxKey"),
                    IsRawExpression = OptBoolAttr(el, "IsRawExpression", false)
                };
                foreach (XElement oEl in el.Elements())
                    if (oEl.Name.LocalName == "Override")
                        b.Overrides[RequireAttr(oEl, "Key")] = RequireAttr(oEl, "Value");
                return b;
            }

            case BlockType.CameraOrPostFX:
            {
                var b = new CameraOrPostFXBlock { FunctionName = RequireAttr(el, "FunctionName") };
                foreach (XElement arg in el.Elements())
                    if (arg.Name.LocalName == "Arg") b.Args.Add(RequireAttr(arg, "Value"));
                return b;
            }

            case BlockType.RawLuaBlock:
                return new RawLuaBlock
                {
                    StartLine = OptIntAttr(el, "StartLine", 0),
                    EndLine = OptIntAttr(el, "EndLine", 0),
                    Source = el.Value.Replace("\r\n", "\n", StringComparison.Ordinal)
                };

            default:
                throw new NotSupportedException($"Unsupported BlockType: {bt}");
        }
    }

    private static string? Attr(XElement el, string name) => el.Attribute(name)?.Value;

    private static string RequireAttr(XElement el, string name) =>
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

    private static int ParseIntAttr(XElement el, string name)
    {
        string raw = RequireAttr(el, name);
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new FormatException($"Invalid integer '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    private static int OptIntAttr(XElement el, string name, int fallback)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new FormatException($"Invalid integer '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    private static int? NullableIntAttr(XElement el, string name)
    {
        string? raw = Attr(el, name);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new FormatException($"Invalid integer '{raw}' for attribute '{name}' on <{el.Name.LocalName}>.");
        return val;
    }

    private static bool OptBoolAttr(XElement el, string name, bool fallback)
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
