using System;
using System.Collections.Generic;
using System.Globalization;

namespace TwoDFighting.Tokens;

internal sealed class LuaBlockParser
{
    private static readonly HashSet<string> CameraPostFxFunctions = new(StringComparer.Ordinal)
    {
        "TriggerScreenShake",
        "TriggerImpactFrame",
        "TriggerPaletteShift",
        "TriggerGravityPinch",
        "EnablePostFX",
        "DisablePostFX",
        "SetPostFXFloat",
        "SetPostFXVec2",
        "SetPostFXColor",
        "TriggerCameraFocus",
        "ClearCameraFocus",
        "SetCameraZoomLimits",
        "TriggerAudioDuck",
        "SetAudioBusVolume",
        "SetAudioBusLowPass"
    };

    private readonly LuaTokenCursor _c;

    public LuaBlockParser(LuaTokenCursor cursor)
    {
        _c = cursor;
    }

    private sealed record StatementEntry(
        ActionBlock? Block,
        string? TeleportTarget,
        string? TeleportX,
        string? TeleportY,
        string? SavePrevTarget,
        string? ZeroVelTarget,
        int StartTok,
        int EndTok);

    public ActionBlock ParseSingleStatement()
    {
        var entries = new List<StatementEntry>(1);
        ParseNextStatementIntoList(entries);
        if (entries.Count == 1 && entries[0].Block != null)
            return entries[0].Block!;
        return entries.Count > 0 ? MakeRaw(entries[0].StartTok, entries[^1].EndTok) : new RawLuaBlock();
    }

    public List<ActionBlock> ParseBlock(bool isCustomLogicRoot = false, params string[] stopKeywords)
    {
        var stopSet = new HashSet<string>(stopKeywords, StringComparer.Ordinal);
        var entries = new List<StatementEntry>();

        while (!_c.IsAtEnd)
        {
            _c.SkipSemicolons();
            if (_c.IsAtEnd) break;

            if (_c.Current.Kind == LuaTokenKind.Keyword && stopSet.Contains(_c.Current.Value))
                break;

            ParseNextStatementIntoList(entries);
        }

        // Collapse Position = NewVec2(x, y) + SavePreviousState() (+ optional SetVelocity(0, 0)) -> TeleportCleanBlock
        var result = new List<ActionBlock>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            StatementEntry cur = entries[i];
            if (cur.TeleportTarget != null &&
                i + 1 < entries.Count &&
                string.Equals(entries[i + 1].SavePrevTarget, cur.TeleportTarget, StringComparison.Ordinal))
            {
                bool zeroVel = false;
                if (i + 2 < entries.Count &&
                    string.Equals(entries[i + 2].ZeroVelTarget, cur.TeleportTarget, StringComparison.Ordinal))
                {
                    zeroVel = true;
                    i += 2;
                }
                else
                {
                    i += 1;
                }

                result.Add(new TeleportCleanBlock
                {
                    Target = cur.TeleportTarget,
                    X = cur.TeleportX!,
                    Y = cur.TeleportY!,
                    ZeroVelocity = zeroVel
                });
                continue;
            }

            if (cur.Block != null)
            {
                result.Add(cur.Block);
            }
            else
            {
                result.Add(MakeRaw(cur.StartTok, cur.EndTok));
            }
        }

        // Strip auto-emitted `local f = character.CurrentActionFrame` when on_customlogic uses frame gates bound to `f`.
        if (isCustomLogicRoot && result.Count > 0 && result[0] is RawLuaBlock firstRaw && UsesFrameVar(result, "f"))
        {
            if (IsStandardFrameLocalDeclaration(firstRaw.Source))
            {
                result.RemoveAt(0);
            }
        }

        return result;
    }

    private static bool IsStandardFrameLocalDeclaration(string source)
    {
        string compact = source.Trim();
        return string.Equals(compact, "local f = character.CurrentActionFrame", StringComparison.Ordinal);
    }

    private static bool UsesFrameVar(List<ActionBlock> blocks, string varName)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            ActionBlock b = blocks[i];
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

    private void ParseNextStatementIntoList(List<StatementEntry> outEntries)
    {
        int stmtStart = _c.Index;

        if (_c.CheckKeyword("if"))
        {
            List<ActionBlock> blocks = ParseIfStatement();
            int end = _c.Index;
            foreach (ActionBlock b in blocks)
            {
                outEntries.Add(WrapBlock(b, stmtStart, end));
            }
            return;
        }

        if (_c.CheckKeyword("for"))
        {
            ActionBlock b = ParseForStatement(stmtStart);
            outEntries.Add(WrapBlock(b, stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("do"))
        {
            _c.ConsumeBlockUntil("end");
            _c.ExpectKeyword("end");
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("while"))
        {
            _c.ConsumeExpression();
            _c.ExpectKeyword("do");
            _c.ConsumeBlockUntil("end");
            _c.ExpectKeyword("end");
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("repeat"))
        {
            _c.ConsumeBlockUntil("until");
            _c.ExpectKeyword("until");
            _c.ConsumeExpression();
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("function"))
        {
            while (!_c.IsAtEnd && !_c.CheckSymbol("(")) _c.Index++;
            _c.ExpectSymbol("(");
            while (!_c.IsAtEnd && !_c.CheckSymbol(")")) _c.Index++;
            _c.ExpectSymbol(")");
            _c.ConsumeBlockUntil("end");
            _c.ExpectKeyword("end");
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("local"))
        {
            if (_c.CheckKeyword("function"))
            {
                _c.Index++;
                _c.Expect(LuaTokenKind.Identifier);
                _c.ExpectSymbol("(");
                while (!_c.IsAtEnd && !_c.CheckSymbol(")")) _c.Index++;
                _c.ExpectSymbol(")");
                _c.ConsumeBlockUntil("end");
                _c.ExpectKeyword("end");
                outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
                return;
            }

            LuaToken firstIdent = _c.Expect(LuaTokenKind.Identifier);
            bool singleIdent = !_c.CheckSymbol(",");
            while (_c.MatchSymbol(","))
            {
                _c.Expect(LuaTokenKind.Identifier);
            }

            if (_c.MatchSymbol("="))
            {
                int rhsStart = _c.Index;
                _c.ConsumeExpression();
                int rhsEnd = _c.Index;
                bool singleRhs = !_c.CheckSymbol(",");
                while (_c.MatchSymbol(","))
                {
                    _c.ConsumeExpression();
                }

                if (singleIdent && singleRhs && TryParseCreateProjectile(rhsStart, rhsEnd, assignVar: firstIdent.Value, isLocal: true, out SpawnProjectileBlock? spb))
                {
                    outEntries.Add(WrapBlock(spb!, stmtStart, _c.Index));
                    return;
                }
            }

            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("return"))
        {
            if (!_c.IsAtEnd && !_c.CheckSymbol(";") &&
                !(_c.Current.Kind == LuaTokenKind.Keyword && _c.Current.Value is "end" or "else" or "elseif" or "until"))
            {
                _c.ConsumeExpression();
                while (_c.MatchSymbol(","))
                {
                    _c.ConsumeExpression();
                }
            }
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("break"))
        {
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchKeyword("goto"))
        {
            _c.Expect(LuaTokenKind.Identifier);
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        if (_c.MatchSymbol("::"))
        {
            _c.Expect(LuaTokenKind.Identifier);
            _c.ExpectSymbol("::");
            outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
            return;
        }

        // Assignment or function call starting with a primary expression
        int lhsStart = _c.Index;
        ConsumePrimaryPrefixExp();
        int lhsEnd = _c.Index;

        if (_c.CheckSymbol("=") || _c.CheckSymbol(","))
        {
            bool multiLhs = false;
            while (_c.MatchSymbol(","))
            {
                multiLhs = true;
                ConsumePrimaryPrefixExp();
            }

            _c.ExpectSymbol("=");
            int rhsStart = _c.Index;
            _c.ConsumeExpression();
            int rhsEnd = _c.Index;
            bool multiRhs = false;
            while (_c.MatchSymbol(","))
            {
                multiRhs = true;
                _c.ConsumeExpression();
            }

            int stmtEnd = _c.Index;
            if (!multiLhs && !multiRhs)
            {
                if (TryParseTeleportPositionAssign(lhsStart, lhsEnd, rhsStart, rhsEnd, out string? target, out string? xExpr, out string? yExpr))
                {
                    outEntries.Add(new StatementEntry(null, target, xExpr, yExpr, null, null, stmtStart, stmtEnd));
                    return;
                }

                if (TryParseSetCustomData(lhsStart, lhsEnd, rhsStart, rhsEnd, out SetCustomDataBlock? scd))
                {
                    outEntries.Add(WrapBlock(scd!, stmtStart, stmtEnd));
                    return;
                }

                if (lhsEnd - lhsStart == 1 && _c.Tokens[lhsStart].Kind == LuaTokenKind.Identifier &&
                    TryParseCreateProjectile(rhsStart, rhsEnd, assignVar: _c.Tokens[lhsStart].Value, isLocal: false, out SpawnProjectileBlock? spb))
                {
                    outEntries.Add(WrapBlock(spb!, stmtStart, stmtEnd));
                    return;
                }
            }

            outEntries.Add(WrapBlock(MakeRaw(stmtStart, stmtEnd), stmtStart, stmtEnd));
            return;
        }

        // Call statement in [stmtStart, lhsEnd)
        StatementEntry? callEntry = ClassifyCallStatement(stmtStart, lhsEnd);
        outEntries.Add(callEntry ?? WrapBlock(MakeRaw(stmtStart, lhsEnd), stmtStart, lhsEnd));
    }

    private void ConsumePrimaryPrefixExp()
    {
        if (_c.CheckSymbol("("))
        {
            _c.ExpectSymbol("(");
            _c.ConsumeExpression();
            _c.ExpectSymbol(")");
            _c.ConsumePrefixSuffixes();
            return;
        }

        if (_c.Check(LuaTokenKind.Identifier))
        {
            _c.Index++;
            _c.ConsumePrefixSuffixes();
            return;
        }

        LuaToken t = _c.Current;
        throw new FormatException($"Unexpected token '{t.Value}' at line {t.Line} while parsing Lua statement.");
    }

    private List<ActionBlock> ParseIfStatement()
    {
        _c.ExpectKeyword("if");
        int condStart = _c.Index;
        _c.ConsumeExpression();
        int condEnd = _c.Index;
        _c.ExpectKeyword("then");

        var branches = new List<(int CondStart, int CondEnd, string CondText, List<ActionBlock> Body)>
        {
            (condStart, condEnd, _c.FormatTokens(condStart, condEnd), ParseBlock(false, "elseif", "else", "end"))
        };

        while (_c.MatchKeyword("elseif"))
        {
            int cStart = _c.Index;
            _c.ConsumeExpression();
            int cEnd = _c.Index;
            _c.ExpectKeyword("then");
            List<ActionBlock> body = ParseBlock(false, "elseif", "else", "end");
            branches.Add((cStart, cEnd, _c.FormatTokens(cStart, cEnd), body));
        }

        List<ActionBlock>? elseBody = null;
        if (_c.MatchKeyword("else"))
        {
            elseBody = ParseBlock(false, "end");
        }

        _c.ExpectKeyword("end");

        if (elseBody == null)
        {
            // Pure frame-equality chain (`if f == 1 then ... elseif f == 9 then ... end`)
            string? sharedFrameVar = null;
            var eqBlocks = new List<ActionBlock>(branches.Count);
            bool allFrameEq = true;

            foreach (var br in branches)
            {
                if (TryMatchFrameEquals(br.CondStart, br.CondEnd, out string? fv, out int frame) &&
                    (sharedFrameVar == null || string.Equals(sharedFrameVar, fv, StringComparison.Ordinal)))
                {
                    sharedFrameVar = fv;
                    eqBlocks.Add(new OnFrameEqualsBlock
                    {
                        FrameVar = fv!,
                        Frame = frame,
                        Body = br.Body
                    });
                }
                else
                {
                    allFrameEq = false;
                    break;
                }
            }

            if (allFrameEq)
            {
                return eqBlocks;
            }

            if (branches.Count == 1 &&
                TryMatchFrameRange(branches[0].CondStart, branches[0].CondEnd, out OnFrameRangeBlock? rangeBlock, branches[0].Body))
            {
                return new List<ActionBlock> { rangeBlock! };
            }
        }

        var ifBlock = new IfConditionBlock
        {
            Condition = branches[0].CondText,
            ThenBody = branches[0].Body,
            ElseBody = elseBody ?? new List<ActionBlock>()
        };
        for (int i = 1; i < branches.Count; i++)
        {
            ifBlock.ElseIfBranches.Add(new ElseIfBranch(branches[i].CondText, branches[i].Body));
        }
        return new List<ActionBlock> { ifBlock };
    }

    private ActionBlock ParseForStatement(int stmtStart)
    {
        _c.ExpectKeyword("for");
        if (_c.Check(LuaTokenKind.Identifier) &&
            _c.Peek(1).Kind == LuaTokenKind.Symbol && _c.Peek(1).Value == "=")
        {
            string iterVar = _c.Expect(LuaTokenKind.Identifier).Value;
            _c.ExpectSymbol("=");
            string startExpr = _c.ReadExpressionFormatted();
            _c.ExpectSymbol(",");
            string endExpr = _c.ReadExpressionFormatted();
            string? stepExpr = null;
            if (_c.MatchSymbol(","))
            {
                stepExpr = _c.ReadExpressionFormatted();
            }
            _c.ExpectKeyword("do");
            List<ActionBlock> body = ParseBlock(false, "end");
            _c.ExpectKeyword("end");

            return new ForLoopBlock
            {
                IteratorVar = iterVar,
                StartExpr = startExpr,
                EndExpr = endExpr,
                StepExpr = stepExpr,
                Body = body
            };
        }

        // Generic `for ... in ... do ... end`
        _c.ConsumeBlockUntil("do");
        _c.ExpectKeyword("do");
        _c.ConsumeBlockUntil("end");
        _c.ExpectKeyword("end");
        return MakeRaw(stmtStart, _c.Index);
    }

    private bool TryMatchFrameEquals(int s, int e, out string? frameVar, out int frame)
    {
        frameVar = null;
        frame = 0;
        if (e - s == 3 &&
            _c.Tokens[s].Kind == LuaTokenKind.Identifier &&
            _c.Tokens[s + 1].Kind == LuaTokenKind.Symbol && _c.Tokens[s + 1].Value == "==" &&
            _c.Tokens[s + 2].Kind == LuaTokenKind.Number &&
            int.TryParse(_c.Tokens[s + 2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out frame))
        {
            frameVar = _c.Tokens[s].Value;
            return true;
        }
        return false;
    }

    private bool TryMatchFrameRange(int s, int e, out OnFrameRangeBlock? block, List<ActionBlock> body)
    {
        block = null;
        int len = e - s;
        if (len == 3 &&
            _c.Tokens[s].Kind == LuaTokenKind.Identifier &&
            _c.Tokens[s + 1].Kind == LuaTokenKind.Symbol &&
            _c.Tokens[s + 2].Kind == LuaTokenKind.Number &&
            int.TryParse(_c.Tokens[s + 2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
        {
            string fv = _c.Tokens[s].Value;
            string op = _c.Tokens[s + 1].Value;
            if (op == "<=")
            {
                block = new OnFrameRangeBlock { FrameVar = fv, StartFrame = null, EndFrame = n, StartExclusive = false, Body = body };
                return true;
            }
            if (op == ">=")
            {
                block = new OnFrameRangeBlock { FrameVar = fv, StartFrame = n, EndFrame = null, StartExclusive = false, Body = body };
                return true;
            }
            if (op == ">")
            {
                block = new OnFrameRangeBlock { FrameVar = fv, StartFrame = n, EndFrame = null, StartExclusive = true, Body = body };
                return true;
            }
        }

        // `<var> >= A and <var> <= B` or `<var> > A and <var> <= B`
        if (len == 7 &&
            _c.Tokens[s].Kind == LuaTokenKind.Identifier &&
            _c.Tokens[s + 1].Kind == LuaTokenKind.Symbol && (_c.Tokens[s + 1].Value is ">=" or ">") &&
            _c.Tokens[s + 2].Kind == LuaTokenKind.Number &&
            _c.Tokens[s + 3].Kind == LuaTokenKind.Keyword && _c.Tokens[s + 3].Value == "and" &&
            _c.Tokens[s + 4].Kind == LuaTokenKind.Identifier &&
            string.Equals(_c.Tokens[s].Value, _c.Tokens[s + 4].Value, StringComparison.Ordinal) &&
            _c.Tokens[s + 5].Kind == LuaTokenKind.Symbol && _c.Tokens[s + 5].Value == "<=" &&
            _c.Tokens[s + 6].Kind == LuaTokenKind.Number &&
            int.TryParse(_c.Tokens[s + 2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int startF) &&
            int.TryParse(_c.Tokens[s + 6].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int endF))
        {
            block = new OnFrameRangeBlock
            {
                FrameVar = _c.Tokens[s].Value,
                StartFrame = startF,
                EndFrame = endF,
                StartExclusive = _c.Tokens[s + 1].Value == ">",
                Body = body
            };
            return true;
        }

        return false;
    }

    private bool TryParseTeleportPositionAssign(int lhsStart, int lhsEnd, int rhsStart, int rhsEnd,
        out string? target, out string? xExpr, out string? yExpr)
    {
        target = null; xExpr = null; yExpr = null;
        if (lhsEnd - lhsStart < 3) return false;
        if (_c.Tokens[lhsEnd - 2].Kind != LuaTokenKind.Symbol || _c.Tokens[lhsEnd - 2].Value != "." ||
            _c.Tokens[lhsEnd - 1].Kind != LuaTokenKind.Identifier || _c.Tokens[lhsEnd - 1].Value != "Position")
            return false;

        if (!TryExtractGlobalCallArgs(rhsStart, rhsEnd, out string? fnName, out List<(int S, int E)>? args) ||
            !string.Equals(fnName, "NewVec2", StringComparison.Ordinal) ||
            args!.Count != 2)
            return false;

        target = _c.FormatTokens(lhsStart, lhsEnd - 2);
        xExpr = _c.FormatTokens(args[0].S, args[0].E);
        yExpr = _c.FormatTokens(args[1].S, args[1].E);
        return true;
    }

    private bool TryParseSetCustomData(int lhsStart, int lhsEnd, int rhsStart, int rhsEnd, out SetCustomDataBlock? block)
    {
        block = null;
        // Pattern: <target>.CustomData["key"]
        if (lhsEnd - lhsStart < 6) return false;
        if (_c.Tokens[lhsEnd - 1].Value != "]" ||
            _c.Tokens[lhsEnd - 2].Kind != LuaTokenKind.String ||
            _c.Tokens[lhsEnd - 3].Value != "[" ||
            _c.Tokens[lhsEnd - 4].Value != "CustomData" ||
            _c.Tokens[lhsEnd - 5].Value != ".")
            return false;

        block = new SetCustomDataBlock
        {
            Target = _c.FormatTokens(lhsStart, lhsEnd - 5),
            Key = _c.Tokens[lhsEnd - 2].Value,
            ValueExpr = _c.FormatTokens(rhsStart, rhsEnd)
        };
        return true;
    }

    private StatementEntry? ClassifyCallStatement(int start, int end)
    {
        if (TryExtractMethodCallArgs(start, end, out string? target, out string? methodName, out List<(int S, int E)>? mArgs))
        {
            if (methodName == "SavePreviousState" && mArgs!.Count == 0)
            {
                return new StatementEntry(null, null, null, null, target, null, start, end);
            }

            if (methodName == "SetVelocity" && mArgs!.Count == 2)
            {
                string vx = _c.FormatTokens(mArgs[0].S, mArgs[0].E);
                string vy = _c.FormatTokens(mArgs[1].S, mArgs[1].E);
                bool isZero = vx == "0" && vy == "0";
                var block = new SetVelocityBlock { Target = target!, Vx = vx, Vy = vy };
                return new StatementEntry(block, null, null, null, null, isZero ? target : null, start, end);
            }

            if (methodName == "Translate" && mArgs!.Count == 2)
            {
                return WrapBlock(new TranslateBlock
                {
                    Target = target!,
                    Dx = _c.FormatTokens(mArgs[0].S, mArgs[0].E),
                    Dy = _c.FormatTokens(mArgs[1].S, mArgs[1].E)
                }, start, end);
            }

            if (methodName == "SetPartOffset" && mArgs!.Count == 4 && TryGetStringLiteral(mArgs[0], out string? partName))
            {
                return WrapBlock(new SetPartOffsetBlock
                {
                    Target = target!,
                    PartName = partName!,
                    X = _c.FormatTokens(mArgs[1].S, mArgs[1].E),
                    Y = _c.FormatTokens(mArgs[2].S, mArgs[2].E),
                    Rotation = _c.FormatTokens(mArgs[3].S, mArgs[3].E)
                }, start, end);
            }

            if (methodName == "SetPartVisible" && mArgs!.Count == 2 && TryGetStringLiteral(mArgs[0], out string? visPart))
            {
                return WrapBlock(new SetPartVisibleBlock
                {
                    Target = target!,
                    PartName = visPart!,
                    VisibleExpr = _c.FormatTokens(mArgs[1].S, mArgs[1].E)
                }, start, end);
            }

            if (methodName is "SetShaderFloat" or "SetShaderColor" && mArgs!.Count >= 2 && TryGetStringLiteral(mArgs[0], out string? uName))
            {
                var vals = new List<string>(mArgs.Count - 1);
                for (int i = 1; i < mArgs.Count; i++) vals.Add(_c.FormatTokens(mArgs[i].S, mArgs[i].E));
                return WrapBlock(new SetShaderUniformBlock
                {
                    Target = target!,
                    Method = methodName,
                    PartName = null,
                    UniformName = uName!,
                    Values = vals
                }, start, end);
            }

            if (methodName is "SetPartShaderFloat" or "SetPartShaderColor" && mArgs!.Count >= 3 &&
                TryGetStringLiteral(mArgs[0], out string? pName) && TryGetStringLiteral(mArgs[1], out string? puName))
            {
                var vals = new List<string>(mArgs.Count - 2);
                for (int i = 2; i < mArgs.Count; i++) vals.Add(_c.FormatTokens(mArgs[i].S, mArgs[i].E));
                return WrapBlock(new SetShaderUniformBlock
                {
                    Target = target!,
                    Method = methodName,
                    PartName = pName,
                    UniformName = puName!,
                    Values = vals
                }, start, end);
            }

            if (methodName == "SpawnAfterimage")
            {
                var args = new List<string>(mArgs!.Count);
                foreach (var a in mArgs) args.Add(_c.FormatTokens(a.S, a.E));
                return WrapBlock(new SpawnAfterimageBlock { Target = target!, Args = args }, start, end);
            }

            return null;
        }

        if (TryExtractGlobalCallArgs(start, end, out string? fnName, out List<(int S, int E)>? gArgs))
        {
            if (fnName == "LerpPart" && gArgs!.Count == 9 && TryGetStringLiteral(gArgs[1], out string? lpPart))
            {
                return WrapBlock(new LerpPartWindowBlock
                {
                    Target = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                    PartName = lpPart!,
                    X0 = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                    Y0 = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                    R0 = _c.FormatTokens(gArgs[4].S, gArgs[4].E),
                    X1 = _c.FormatTokens(gArgs[5].S, gArgs[5].E),
                    Y1 = _c.FormatTokens(gArgs[6].S, gArgs[6].E),
                    R1 = _c.FormatTokens(gArgs[7].S, gArgs[7].E),
                    TExpr = _c.FormatTokens(gArgs[8].S, gArgs[8].E)
                }, start, end);
            }

            if (fnName == "ApplyHitForce" && (gArgs!.Count == 5 || gArgs.Count == 6))
            {
                return WrapBlock(new ApplyHitForceBlock
                {
                    Attacker = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                    Defender = _c.FormatTokens(gArgs[1].S, gArgs[1].E),
                    Damage = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                    HitStun = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                    KnockbackPct = _c.FormatTokens(gArgs[4].S, gArgs[4].E),
                    VerticalBoostPct = gArgs.Count == 6 ? _c.FormatTokens(gArgs[5].S, gArgs[5].E) : null
                }, start, end);
            }

            if (fnName == "ApplyLaunchForce" && gArgs!.Count == 6)
            {
                return WrapBlock(new ApplyLaunchForceBlock
                {
                    Attacker = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                    Defender = _c.FormatTokens(gArgs[1].S, gArgs[1].E),
                    Damage = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                    HitStun = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                    HorizontalPct = _c.FormatTokens(gArgs[4].S, gArgs[4].E),
                    VerticalPct = _c.FormatTokens(gArgs[5].S, gArgs[5].E)
                }, start, end);
            }

            if (fnName == "SetHitbox" && gArgs!.Count == 5)
            {
                return WrapBlock(new SetHitboxBlock
                {
                    SkillExpr = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                    XOffsetPct = _c.FormatTokens(gArgs[1].S, gArgs[1].E),
                    YOffsetPct = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                    WidthPct = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                    HeightPct = _c.FormatTokens(gArgs[4].S, gArgs[4].E)
                }, start, end);
            }

            if (fnName == "SetHitstop" && gArgs!.Count == 1)
            {
                return WrapBlock(new SetHitstopBlock
                {
                    Frames = _c.FormatTokens(gArgs[0].S, gArgs[0].E)
                }, start, end);
            }

            if (fnName == "CreateProjectile" && TryParseCreateProjectile(start, end, assignVar: null, isLocal: false, out SpawnProjectileBlock? spb))
            {
                return WrapBlock(spb!, start, end);
            }

            if (fnName == "SpawnVFX" && gArgs!.Count == 2 && TryParseTableKeyValues(gArgs[1].S, gArgs[1].E, out Dictionary<string, (int S, int E)>? vfxFields))
            {
                var fields = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var kv in vfxFields!)
                {
                    fields[kv.Key] = _c.FormatTokens(kv.Value.S, kv.Value.E);
                }
                return WrapBlock(new SpawnVFXBlock
                {
                    Owner = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                    ConfigFields = fields
                }, start, end);
            }

            if (fnName == "PlaySkillSfx" && (gArgs!.Count == 2 || gArgs.Count == 3))
            {
                string owner = _c.FormatTokens(gArgs[0].S, gArgs[0].E);
                string sfxKey;
                bool isRaw = false;
                int ks = gArgs[1].S, ke = gArgs[1].E;
                if (ke - ks == 3 &&
                    _c.Tokens[ks].Kind == LuaTokenKind.Identifier && _c.Tokens[ks].Value == "SFX" &&
                    _c.Tokens[ks + 1].Value == "." &&
                    _c.Tokens[ks + 2].Kind == LuaTokenKind.Identifier)
                {
                    sfxKey = _c.Tokens[ks + 2].Value;
                }
                else
                {
                    sfxKey = _c.FormatTokens(ks, ke);
                    isRaw = true;
                }

                var overrides = new Dictionary<string, string>(StringComparer.Ordinal);
                if (gArgs.Count == 3 && TryParseTableKeyValues(gArgs[2].S, gArgs[2].E, out var ovFields))
                {
                    foreach (var kv in ovFields!)
                    {
                        overrides[kv.Key] = _c.FormatTokens(kv.Value.S, kv.Value.E);
                    }
                }
                else if (gArgs.Count == 3)
                {
                    return null;
                }

                return WrapBlock(new PlaySkillSfxBlock
                {
                    Owner = owner,
                    SfxKey = sfxKey,
                    IsRawExpression = isRaw,
                    Overrides = overrides
                }, start, end);
            }

            if (fnName != null && CameraPostFxFunctions.Contains(fnName))
            {
                var args = new List<string>(gArgs!.Count);
                foreach (var a in gArgs) args.Add(_c.FormatTokens(a.S, a.E));
                return WrapBlock(new CameraOrPostFXBlock { FunctionName = fnName, Args = args }, start, end);
            }
        }

        return null;
    }

    private bool TryParseCreateProjectile(int start, int end, string? assignVar, bool isLocal, out SpawnProjectileBlock? block)
    {
        block = null;
        if (!TryExtractGlobalCallArgs(start, end, out string? fnName, out List<(int S, int E)>? args) ||
            fnName != "CreateProjectile" || args!.Count != 2)
            return false;

        if (!TryParseTableKeyValues(args[1].S, args[1].E, out Dictionary<string, (int S, int E)>? tableFields))
            return false;

        var spb = new SpawnProjectileBlock
        {
            Owner = _c.FormatTokens(args[0].S, args[0].E),
            AssignToVar = assignVar,
            IsLocalAssign = isLocal
        };

        foreach (var kv in tableFields!)
        {
            if (kv.Key == "trajectory")
            {
                if (TryParseInlineFunction(kv.Value.S, kv.Value.E, out List<string>? parms, out List<ActionBlock>? body))
                {
                    if (parms!.Count >= 1) spb.TrajectoryProjParam = parms[0];
                    if (parms.Count >= 2) spb.TrajectoryDtParam = parms[1];
                    spb.Trajectory = body!;
                }
                else
                {
                    spb.TrajectoryPresetExpr = _c.FormatTokens(kv.Value.S, kv.Value.E);
                }
                continue;
            }

            if (kv.Key == "on_hit")
            {
                if (TryParseInlineFunction(kv.Value.S, kv.Value.E, out List<string>? parms, out List<ActionBlock>? body))
                {
                    if (parms!.Count >= 3) spb.OnHitProjParam = parms[2];
                    spb.OnHit = body!;
                }
                else
                {
                    spb.ConfigFields["on_hit"] = _c.FormatTokens(kv.Value.S, kv.Value.E);
                }
                continue;
            }

            spb.ConfigFields[kv.Key] = _c.FormatTokens(kv.Value.S, kv.Value.E);
        }

        block = spb;
        return true;
    }

    private bool TryParseInlineFunction(int s, int e, out List<string>? paramNames, out List<ActionBlock>? body)
    {
        paramNames = null;
        body = null;
        if (e <= s || _c.Tokens[s].Kind != LuaTokenKind.Keyword || _c.Tokens[s].Value != "function")
            return false;

        int saved = _c.Index;
        try
        {
            _c.Index = s + 1;
            _c.ExpectSymbol("(");
            paramNames = new List<string>();
            while (!_c.IsAtEnd && !_c.CheckSymbol(")"))
            {
                if (_c.Check(LuaTokenKind.Identifier))
                {
                    paramNames.Add(_c.Current.Value);
                }
                _c.Index++;
                _c.MatchSymbol(",");
            }
            _c.ExpectSymbol(")");
            var inner = new LuaBlockParser(_c);
            body = inner.ParseBlock(false, "end");
            _c.ExpectKeyword("end");
            return _c.Index == e;
        }
        finally
        {
            _c.Index = saved;
        }
    }

    private bool TryParseTableKeyValues(int s, int e, out Dictionary<string, (int S, int E)>? fields)
    {
        fields = null;
        if (e - s < 2 || _c.Tokens[s].Value != "{" || _c.Tokens[e - 1].Value != "}")
            return false;

        fields = new Dictionary<string, (int S, int E)>(StringComparer.Ordinal);
        int saved = _c.Index;
        try
        {
            _c.Index = s + 1;
            while (_c.Index < e - 1)
            {
                string key;
                if (_c.Check(LuaTokenKind.Identifier) && _c.Peek(1).Value == "=")
                {
                    key = _c.Current.Value;
                    _c.Index += 2;
                }
                else
                {
                    return false;
                }

                var range = _c.ReadExpressionRange();
                fields[key] = range;

                if (_c.Index < e - 1 && (_c.CheckSymbol(",") || _c.CheckSymbol(";")))
                {
                    _c.Index++;
                }
            }
            return true;
        }
        finally
        {
            _c.Index = saved;
        }
    }

    private bool TryExtractGlobalCallArgs(int s, int e, out string? fnName, out List<(int S, int E)>? args)
    {
        fnName = null;
        args = null;
        if (e - s < 3) return false;
        if (_c.Tokens[s].Kind != LuaTokenKind.Identifier ||
            _c.Tokens[s + 1].Kind != LuaTokenKind.Symbol || _c.Tokens[s + 1].Value != "(" ||
            _c.Tokens[e - 1].Kind != LuaTokenKind.Symbol || _c.Tokens[e - 1].Value != ")")
            return false;

        fnName = _c.Tokens[s].Value;
        return TrySplitCallArgs(s + 1, e - 1, out args);
    }

    private bool TryExtractMethodCallArgs(int s, int e, out string? target, out string? methodName, out List<(int S, int E)>? args)
    {
        target = null;
        methodName = null;
        args = null;
        if (e - s < 5) return false;
        if (_c.Tokens[e - 1].Kind != LuaTokenKind.Symbol || _c.Tokens[e - 1].Value != ")")
            return false;

        // Walk backward to find matching '(' of the final call
        int parenDepth = 0;
        int openIdx = -1;
        for (int i = e - 1; i >= s; i--)
        {
            string sym = _c.Tokens[i].Value;
            if (_c.Tokens[i].Kind == LuaTokenKind.Symbol)
            {
                if (sym == ")") parenDepth++;
                else if (sym == "(")
                {
                    parenDepth--;
                    if (parenDepth == 0)
                    {
                        openIdx = i;
                        break;
                    }
                }
            }
        }

        if (openIdx - 2 < s) return false;
        if (_c.Tokens[openIdx - 1].Kind != LuaTokenKind.Identifier ||
            _c.Tokens[openIdx - 2].Kind != LuaTokenKind.Symbol || _c.Tokens[openIdx - 2].Value != ":")
            return false;

        if (openIdx - 2 <= s) return false;

        target = _c.FormatTokens(s, openIdx - 2);
        methodName = _c.Tokens[openIdx - 1].Value;
        return TrySplitCallArgs(openIdx, e - 1, out args);
    }

    private bool TrySplitCallArgs(int openParenIdx, int closeParenIdx, out List<(int S, int E)> args)
    {
        args = new List<(int S, int E)>();
        if (openParenIdx + 1 == closeParenIdx)
            return true;

        int saved = _c.Index;
        try
        {
            _c.Index = openParenIdx + 1;
            while (_c.Index < closeParenIdx)
            {
                var range = _c.ReadExpressionRange();
                args.Add(range);
                if (_c.Index < closeParenIdx)
                {
                    if (!_c.MatchSymbol(","))
                        return false;
                }
            }
            return _c.Index == closeParenIdx;
        }
        finally
        {
            _c.Index = saved;
        }
    }

    private bool TryGetStringLiteral((int S, int E) range, out string? value)
    {
        value = null;
        if (range.E - range.S == 1 && _c.Tokens[range.S].Kind == LuaTokenKind.String)
        {
            value = _c.Tokens[range.S].Value;
            return true;
        }
        return false;
    }

    private RawLuaBlock MakeRaw(int startTok, int endTok)
    {
        int actualEnd = Math.Max(startTok + 1, endTok);
        string raw = _c.SliceRaw(startTok, actualEnd);
        int startLine = _c.Tokens[Math.Clamp(startTok, 0, _c.Tokens.Count - 1)].Line;
        int endTokIdx = Math.Clamp(actualEnd - 1, 0, _c.Tokens.Count - 1);
        string endSlice = _c.Tokens[endTokIdx].Value;
        int extraLines = endSlice.Split('\n').Length - 1;
        int endLine = _c.Tokens[endTokIdx].Line + extraLines;

        return new RawLuaBlock
        {
            Source = LuaTokenCursor.DedentRawSource(raw),
            StartLine = startLine,
            EndLine = Math.Max(startLine, endLine)
        };
    }

    private static StatementEntry WrapBlock(ActionBlock block, int s, int e) =>
        new(block, null, null, null, null, null, s, e);
}
