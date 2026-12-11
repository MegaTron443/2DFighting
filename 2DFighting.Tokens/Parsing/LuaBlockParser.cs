using System;
using System.Collections.Generic;
using System.Globalization;

namespace TwoDFighting.Tokens;

internal sealed class LuaBlockParser
{
    private readonly LuaTokenCursor _c;
    private readonly LuaCallClassifier _classifier;

    public LuaBlockParser(LuaTokenCursor cursor)
    {
        _c = cursor;
        _classifier = new LuaCallClassifier(cursor, WrapBlock);
    }

    public ActionBlock ParseSingleStatement()
    {
        var entries = new List<LuaStatementEntry>(1);
        ParseNextStatementIntoList(entries);
        if (entries.Count == 1 && entries[0].Block != null)
            return entries[0].Block!;
        return entries.Count > 0 ? MakeRaw(entries[0].StartTok, entries[^1].EndTok) : new RawLuaBlock();
    }

    public List<ActionBlock> ParseBlock(bool isCustomLogicRoot = false, params string[] stopKeywords)
    {
        var stopSet = new HashSet<string>(stopKeywords, StringComparer.Ordinal);
        var entries = new List<LuaStatementEntry>();

        while (!_c.IsAtEnd)
        {
            _c.SkipSemicolons();
            if (_c.IsAtEnd) break;
            if (_c.Current.Kind == LuaTokenKind.Keyword && stopSet.Contains(_c.Current.Value))
                break;

            ParseNextStatementIntoList(entries);
        }

        var result = new List<ActionBlock>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            LuaStatementEntry cur = entries[i];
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

                var tcBlock = new TeleportCleanBlock
                {
                    Target = cur.TeleportTarget,
                    X = cur.TeleportX!,
                    Y = cur.TeleportY!,
                    ZeroVelocity = zeroVel
                };
                string? markerId = _c.TryGetStartMarkerId(cur.StartTok);
                if (!string.IsNullOrEmpty(markerId))
                    tcBlock.Id = markerId;

                result.Add(tcBlock);
                continue;
            }

            result.Add(cur.Block ?? MakeRaw(cur.StartTok, cur.EndTok));
        }

        if (isCustomLogicRoot && result.Count > 0 && result[0] is RawLuaBlock firstRaw && UsesFrameVar(result, "f"))
        {
            if (string.Equals(firstRaw.Source.Trim(), "local f = character.CurrentActionFrame", StringComparison.Ordinal))
                result.RemoveAt(0);
        }

        return result;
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
                    if (UsesFrameVar(br.Body, varName)) return true;
            }
            if (b is ForLoopBlock fl && UsesFrameVar(fl.Body, varName))
                return true;
        }
        return false;
    }

    private void ParseNextStatementIntoList(List<LuaStatementEntry> outEntries)
    {
        int stmtStart = _c.Index;

        if (_c.CheckKeyword("if"))
        {
            List<ActionBlock> blocks = ParseIfStatement();
            int end = _c.Index;
            for (int bi = 0; bi < blocks.Count; bi++)
                outEntries.Add(WrapBlock(blocks[bi], bi == 0 ? stmtStart : -1, end));
            return;
        }

        if (_c.CheckKeyword("for"))
        {
            outEntries.Add(WrapBlock(ParseForStatement(stmtStart), stmtStart, _c.Index));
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
            ParseLocalStatement(stmtStart, outEntries);
            return;
        }

        if (_c.MatchKeyword("return"))
        {
            if (!_c.IsAtEnd && !_c.CheckSymbol(";") &&
                !(_c.Current.Kind == LuaTokenKind.Keyword && _c.Current.Value is "end" or "else" or "elseif" or "until"))
            {
                _c.ConsumeExpression();
                while (_c.MatchSymbol(",")) _c.ConsumeExpression();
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

        int lhsStart = _c.Index;
        ConsumePrimaryPrefixExp();
        int lhsEnd = _c.Index;

        if (_c.CheckSymbol("=") || _c.CheckSymbol(","))
        {
            ParseAssignmentStatement(stmtStart, lhsStart, lhsEnd, outEntries);
            return;
        }

        LuaStatementEntry? callEntry = _classifier.ClassifyCallStatement(stmtStart, lhsEnd);
        outEntries.Add(callEntry ?? WrapBlock(MakeRaw(stmtStart, lhsEnd), stmtStart, lhsEnd));
    }

    private void ParseLocalStatement(int stmtStart, List<LuaStatementEntry> outEntries)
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
            _c.Expect(LuaTokenKind.Identifier);

        if (_c.MatchSymbol("="))
        {
            int rhsStart = _c.Index;
            _c.ConsumeExpression();
            int rhsEnd = _c.Index;
            bool singleRhs = !_c.CheckSymbol(",");
            while (_c.MatchSymbol(",")) _c.ConsumeExpression();

            if (singleIdent && singleRhs &&
                _classifier.TryParseCreateProjectile(rhsStart, rhsEnd, assignVar: firstIdent.Value, isLocal: true, out SpawnProjectileBlock? spb))
            {
                outEntries.Add(WrapBlock(spb!, stmtStart, _c.Index));
                return;
            }
        }

        outEntries.Add(WrapBlock(MakeRaw(stmtStart, _c.Index), stmtStart, _c.Index));
    }

    private void ParseAssignmentStatement(int stmtStart, int lhsStart, int lhsEnd, List<LuaStatementEntry> outEntries)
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
            if (_classifier.TryParseTeleportPositionAssign(lhsStart, lhsEnd, rhsStart, rhsEnd, out string? target, out string? xExpr, out string? yExpr))
            {
                outEntries.Add(new LuaStatementEntry(null, target, xExpr, yExpr, null, null, stmtStart, stmtEnd));
                return;
            }

            if (_classifier.TryParseSetCustomData(lhsStart, lhsEnd, rhsStart, rhsEnd, out SetCustomDataBlock? scd))
            {
                outEntries.Add(WrapBlock(scd!, stmtStart, stmtEnd));
                return;
            }

            if (lhsEnd - lhsStart == 1 && _c.Tokens[lhsStart].Kind == LuaTokenKind.Identifier &&
                _classifier.TryParseCreateProjectile(rhsStart, rhsEnd, assignVar: _c.Tokens[lhsStart].Value, isLocal: false, out SpawnProjectileBlock? spb))
            {
                outEntries.Add(WrapBlock(spb!, stmtStart, stmtEnd));
                return;
            }
        }

        outEntries.Add(WrapBlock(MakeRaw(stmtStart, stmtEnd), stmtStart, stmtEnd));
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
            branches.Add((cStart, cEnd, _c.FormatTokens(cStart, cEnd), ParseBlock(false, "elseif", "else", "end")));
        }

        List<ActionBlock>? elseBody = _c.MatchKeyword("else") ? ParseBlock(false, "end") : null;
        _c.ExpectKeyword("end");

        if (elseBody == null)
        {
            string? sharedFrameVar = null;
            var eqBlocks = new List<ActionBlock>(branches.Count);
            bool allFrameEq = true;

            foreach (var br in branches)
            {
                if (_c.TryMatchFrameEquals(br.CondStart, br.CondEnd, out string? fv, out int frame) &&
                    (sharedFrameVar == null || string.Equals(sharedFrameVar, fv, StringComparison.Ordinal)))
                {
                    sharedFrameVar = fv;
                    eqBlocks.Add(new OnFrameEqualsBlock { FrameVar = fv!, Frame = frame, Body = br.Body });
                }
                else
                {
                    allFrameEq = false;
                    break;
                }
            }

            if (allFrameEq) return eqBlocks;

            if (branches.Count == 1 && _c.TryMatchFrameRange(branches[0].CondStart, branches[0].CondEnd, out OnFrameRangeBlock? rangeBlock, branches[0].Body))
                return new List<ActionBlock> { rangeBlock! };
        }

        var ifBlock = new IfConditionBlock
        {
            Condition = branches[0].CondText,
            ThenBody = branches[0].Body,
            ElseBody = elseBody ?? new List<ActionBlock>()
        };
        for (int i = 1; i < branches.Count; i++)
            ifBlock.ElseIfBranches.Add(new ElseIfBranch(branches[i].CondText, branches[i].Body));
        return new List<ActionBlock> { ifBlock };
    }

    private ActionBlock ParseForStatement(int stmtStart)
    {
        _c.ExpectKeyword("for");
        if (_c.Check(LuaTokenKind.Identifier) && _c.Peek(1).Kind == LuaTokenKind.Symbol && _c.Peek(1).Value == "=")
        {
            string iterVar = _c.Expect(LuaTokenKind.Identifier).Value;
            _c.ExpectSymbol("=");
            string startExpr = _c.ReadExpressionFormatted();
            _c.ExpectSymbol(",");
            string endExpr = _c.ReadExpressionFormatted();
            string? stepExpr = _c.MatchSymbol(",") ? _c.ReadExpressionFormatted() : null;
            _c.ExpectKeyword("do");
            List<ActionBlock> body = ParseBlock(false, "end");
            _c.ExpectKeyword("end");

            return new ForLoopBlock { IteratorVar = iterVar, StartExpr = startExpr, EndExpr = endExpr, StepExpr = stepExpr, Body = body };
        }

        _c.ConsumeBlockUntil("do");
        _c.ExpectKeyword("do");
        _c.ConsumeBlockUntil("end");
        _c.ExpectKeyword("end");
        return MakeRaw(stmtStart, _c.Index);
    }

    private RawLuaBlock MakeRaw(int startTok, int endTok)
    {
        int actualEnd = Math.Max(startTok + 1, endTok);
        string raw = _c.SliceRaw(startTok, actualEnd);
        int startLine = _c.Tokens[Math.Clamp(startTok, 0, _c.Tokens.Count - 1)].Line;
        int endTokIdx = Math.Clamp(actualEnd - 1, 0, _c.Tokens.Count - 1);
        int extraLines = _c.Tokens[endTokIdx].Value.Split('\n').Length - 1;
        int endLine = _c.Tokens[endTokIdx].Line + extraLines;

        return new RawLuaBlock
        {
            Source = LuaTokenCursor.DedentRawSource(raw),
            StartLine = startLine,
            EndLine = Math.Max(startLine, endLine)
        };
    }

    private LuaStatementEntry WrapBlock(ActionBlock block, int s, int e)
    {
        if (s >= 0 && string.IsNullOrEmpty(block.Id))
        {
            string? markerId = _c.TryGetStartMarkerId(s);
            if (!string.IsNullOrEmpty(markerId))
                block.Id = markerId;
        }
        return new LuaStatementEntry(block, null, null, null, null, null, s, e);
    }
}
