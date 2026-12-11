using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace TwoDFighting.Tokens;

/// <summary>
/// Deserializes AvaloniaXML elements into typed <see cref="ActionBlock"/> nodes.
/// </summary>
internal static class AvaloniaXmlBlockReader
{
    internal static ActionBlock ParseActionBlock(XElement el)
    {
        ActionBlock block = ParseActionBlockCore(el);
        block.Id = AvaloniaXmlToIrDeserializer.Attr(el, "Id") ?? string.Empty;
        return block;
    }

    private static ActionBlock ParseActionBlockCore(XElement el)
    {
        string typeStr = AvaloniaXmlToIrDeserializer.Attr(el, "BlockType") ?? el.Name.LocalName;
        if (!Enum.TryParse<BlockType>(typeStr, ignoreCase: false, out BlockType bt))
            throw new FormatException($"Unknown BlockType '{typeStr}' on <{el.Name.LocalName}>.");

        switch (bt)
        {
            case BlockType.OnFrameEquals:
            {
                var b = new OnFrameEqualsBlock
                {
                    Frame = AvaloniaXmlToIrDeserializer.ParseIntAttr(el, "Frame"),
                    FrameVar = AvaloniaXmlToIrDeserializer.Attr(el, "FrameVar") ?? "f"
                };
                foreach (XElement child in el.Elements()) b.Body.Add(ParseActionBlock(child));
                return b;
            }

            case BlockType.OnFrameRange:
            {
                var b = new OnFrameRangeBlock
                {
                    StartFrame = AvaloniaXmlToIrDeserializer.NullableIntAttr(el, "StartFrame"),
                    EndFrame = AvaloniaXmlToIrDeserializer.NullableIntAttr(el, "EndFrame"),
                    StartExclusive = AvaloniaXmlToIrDeserializer.OptBoolAttr(el, "StartExclusive", false),
                    FrameVar = AvaloniaXmlToIrDeserializer.Attr(el, "FrameVar") ?? "f"
                };
                foreach (XElement child in el.Elements()) b.Body.Add(ParseActionBlock(child));
                return b;
            }

            case BlockType.IfCondition:
            {
                var b = new IfConditionBlock
                {
                    Condition = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Condition")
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
                            b.ElseIfBranches.Add(new ElseIfBranch(AvaloniaXmlToIrDeserializer.RequireAttr(sub, "Condition"), brBody));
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
                    IteratorVar = AvaloniaXmlToIrDeserializer.Attr(el, "IteratorVar") ?? "i",
                    StartExpr = AvaloniaXmlToIrDeserializer.Attr(el, "StartExpr") ?? "1",
                    EndExpr = AvaloniaXmlToIrDeserializer.Attr(el, "EndExpr") ?? "1",
                    StepExpr = AvaloniaXmlToIrDeserializer.Attr(el, "StepExpr")
                };
                foreach (XElement child in el.Elements()) b.Body.Add(ParseActionBlock(child));
                return b;
            }

            case BlockType.LerpPartWindow:
                return new LerpPartWindowBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "character",
                    PartName = AvaloniaXmlToIrDeserializer.RequireAttr(el, "PartName"),
                    X0 = AvaloniaXmlToIrDeserializer.RequireAttr(el, "X0"),
                    Y0 = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Y0"),
                    R0 = AvaloniaXmlToIrDeserializer.RequireAttr(el, "R0"),
                    X1 = AvaloniaXmlToIrDeserializer.RequireAttr(el, "X1"),
                    Y1 = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Y1"),
                    R1 = AvaloniaXmlToIrDeserializer.RequireAttr(el, "R1"),
                    TExpr = AvaloniaXmlToIrDeserializer.RequireAttr(el, "TExpr")
                };

            case BlockType.SetPartOffset:
                return new SetPartOffsetBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "character",
                    PartName = AvaloniaXmlToIrDeserializer.RequireAttr(el, "PartName"),
                    X = AvaloniaXmlToIrDeserializer.RequireAttr(el, "X"),
                    Y = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Y"),
                    Rotation = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Rotation")
                };

            case BlockType.SetPartVisible:
                return new SetPartVisibleBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "character",
                    PartName = AvaloniaXmlToIrDeserializer.RequireAttr(el, "PartName"),
                    VisibleExpr = AvaloniaXmlToIrDeserializer.RequireAttr(el, "VisibleExpr")
                };

            case BlockType.SetShaderUniform:
            {
                var b = new SetShaderUniformBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "character",
                    Method = AvaloniaXmlToIrDeserializer.Attr(el, "Method") ?? "SetShaderFloat",
                    PartName = AvaloniaXmlToIrDeserializer.Attr(el, "PartName"),
                    UniformName = AvaloniaXmlToIrDeserializer.RequireAttr(el, "UniformName")
                };
                foreach (XElement arg in el.Elements())
                    if (arg.Name.LocalName == "Arg") b.Values.Add(AvaloniaXmlToIrDeserializer.RequireAttr(arg, "Value"));
                return b;
            }

            case BlockType.SpawnAfterimage:
            {
                var b = new SpawnAfterimageBlock { Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "character" };
                foreach (XElement arg in el.Elements())
                    if (arg.Name.LocalName == "Arg") b.Args.Add(AvaloniaXmlToIrDeserializer.RequireAttr(arg, "Value"));
                return b;
            }

            case BlockType.SetVelocity:
                return new SetVelocityBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "player",
                    Vx = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Vx"),
                    Vy = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Vy")
                };

            case BlockType.Translate:
                return new TranslateBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "player",
                    Dx = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Dx"),
                    Dy = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Dy")
                };

            case BlockType.TeleportClean:
                return new TeleportCleanBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "player",
                    X = AvaloniaXmlToIrDeserializer.RequireAttr(el, "X"),
                    Y = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Y"),
                    ZeroVelocity = AvaloniaXmlToIrDeserializer.OptBoolAttr(el, "ZeroVelocity", false)
                };

            case BlockType.SetCustomData:
                return new SetCustomDataBlock
                {
                    Target = AvaloniaXmlToIrDeserializer.Attr(el, "Target") ?? "character",
                    Key = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Key"),
                    ValueExpr = AvaloniaXmlToIrDeserializer.RequireAttr(el, "ValueExpr")
                };

            case BlockType.ApplyHitForce:
                return new ApplyHitForceBlock
                {
                    Attacker = AvaloniaXmlToIrDeserializer.Attr(el, "Attacker") ?? "player",
                    Defender = AvaloniaXmlToIrDeserializer.Attr(el, "Defender") ?? "target",
                    Damage = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Damage"),
                    HitStun = AvaloniaXmlToIrDeserializer.RequireAttr(el, "HitStun"),
                    KnockbackPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "KnockbackPct"),
                    VerticalBoostPct = AvaloniaXmlToIrDeserializer.Attr(el, "VerticalBoostPct")
                };

            case BlockType.ApplyLaunchForce:
                return new ApplyLaunchForceBlock
                {
                    Attacker = AvaloniaXmlToIrDeserializer.Attr(el, "Attacker") ?? "player",
                    Defender = AvaloniaXmlToIrDeserializer.Attr(el, "Defender") ?? "target",
                    Damage = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Damage"),
                    HitStun = AvaloniaXmlToIrDeserializer.RequireAttr(el, "HitStun"),
                    HorizontalPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "HorizontalPct"),
                    VerticalPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "VerticalPct")
                };

            case BlockType.SetHitbox:
                return new SetHitboxBlock
                {
                    SkillExpr = AvaloniaXmlToIrDeserializer.Attr(el, "SkillExpr") ?? "skill",
                    XOffsetPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "XOffsetPct"),
                    YOffsetPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "YOffsetPct"),
                    WidthPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "WidthPct"),
                    HeightPct = AvaloniaXmlToIrDeserializer.RequireAttr(el, "HeightPct")
                };

            case BlockType.SetHitstop:
                return new SetHitstopBlock { Frames = AvaloniaXmlToIrDeserializer.RequireAttr(el, "Frames") };

            case BlockType.SpawnProjectile:
            {
                var b = new SpawnProjectileBlock
                {
                    Owner = AvaloniaXmlToIrDeserializer.Attr(el, "Owner") ?? "player",
                    AssignToVar = AvaloniaXmlToIrDeserializer.Attr(el, "AssignToVar"),
                    IsLocalAssign = AvaloniaXmlToIrDeserializer.OptBoolAttr(el, "IsLocalAssign", false),
                    TrajectoryPresetExpr = AvaloniaXmlToIrDeserializer.Attr(el, "TrajectoryPresetExpr"),
                    TrajectoryProjParam = AvaloniaXmlToIrDeserializer.Attr(el, "TrajectoryProjParam") ?? "proj",
                    TrajectoryDtParam = AvaloniaXmlToIrDeserializer.Attr(el, "TrajectoryDtParam") ?? "dt",
                    OnHitProjParam = AvaloniaXmlToIrDeserializer.Attr(el, "OnHitProjParam") ?? "proj"
                };
                foreach (XElement sub in el.Elements())
                {
                    switch (sub.Name.LocalName)
                    {
                        case "SpawnProjectile.Config":
                            foreach (XElement fEl in sub.Elements())
                                if (fEl.Name.LocalName == "Field")
                                    b.ConfigFields[AvaloniaXmlToIrDeserializer.RequireAttr(fEl, "Key")] =
                                        AvaloniaXmlToIrDeserializer.RequireAttr(fEl, "Value");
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
                var b = new SpawnVFXBlock { Owner = AvaloniaXmlToIrDeserializer.Attr(el, "Owner") ?? "player" };
                foreach (XElement fEl in el.Elements())
                    if (fEl.Name.LocalName == "Field")
                        b.ConfigFields[AvaloniaXmlToIrDeserializer.RequireAttr(fEl, "Key")] =
                            AvaloniaXmlToIrDeserializer.RequireAttr(fEl, "Value");
                return b;
            }

            case BlockType.PlaySkillSfx:
            {
                var b = new PlaySkillSfxBlock
                {
                    Owner = AvaloniaXmlToIrDeserializer.Attr(el, "Owner") ?? "player",
                    SfxKey = AvaloniaXmlToIrDeserializer.RequireAttr(el, "SfxKey"),
                    IsRawExpression = AvaloniaXmlToIrDeserializer.OptBoolAttr(el, "IsRawExpression", false)
                };
                foreach (XElement oEl in el.Elements())
                    if (oEl.Name.LocalName == "Override")
                        b.Overrides[AvaloniaXmlToIrDeserializer.RequireAttr(oEl, "Key")] =
                            AvaloniaXmlToIrDeserializer.RequireAttr(oEl, "Value");
                return b;
            }

            case BlockType.CameraOrPostFX:
            {
                var b = new CameraOrPostFXBlock { FunctionName = AvaloniaXmlToIrDeserializer.RequireAttr(el, "FunctionName") };
                foreach (XElement arg in el.Elements())
                    if (arg.Name.LocalName == "Arg") b.Args.Add(AvaloniaXmlToIrDeserializer.RequireAttr(arg, "Value"));
                return b;
            }

            case BlockType.RawLuaBlock:
                return new RawLuaBlock
                {
                    StartLine = AvaloniaXmlToIrDeserializer.OptIntAttr(el, "StartLine", 0),
                    EndLine = AvaloniaXmlToIrDeserializer.OptIntAttr(el, "EndLine", 0),
                    Source = el.Value.Replace("\r\n", "\n", StringComparison.Ordinal)
                };

            default:
                throw new NotSupportedException($"Unsupported BlockType: {bt}");
        }
    }
}
