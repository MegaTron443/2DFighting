using System;
using System.Collections.Generic;

namespace TwoDFighting.Tokens;

public sealed class LuaToIrParser
{
    public CharacterIr Parse(string luaSource)
    {
        var lexer = new LuaLexer(luaSource);
        List<LuaToken> tokens = lexer.Tokenize();
        var cursor = new LuaTokenCursor(lexer.Source, tokens, lexer.Markers);
        var ir = new CharacterIr();
        bool parsedCharacter = false;

        while (!cursor.IsAtEnd)
        {
            cursor.SkipSemicolons();
            if (cursor.IsAtEnd) break;

            int stmtStart = cursor.Index;

            if (cursor.CheckKeyword("local"))
            {
                cursor.Index++;

                if (cursor.CheckKeyword("function"))
                {
                    ConsumeTopLevelLocalFunction(cursor);
                    AddPreludeRaw(ir, cursor, stmtStart, cursor.Index);
                    continue;
                }

                if (cursor.Check(LuaTokenKind.Identifier) &&
                    cursor.Peek(1).Kind == LuaTokenKind.Symbol && cursor.Peek(1).Value == "=")
                {
                    string varName = cursor.Current.Value;
                    cursor.Index += 2;

                    if (string.Equals(varName, "SFX", StringComparison.Ordinal) && cursor.CheckSymbol("{"))
                    {
                        LuaCharacterSectionParsers.ParseSfxBank(cursor, ir);
                        continue;
                    }

                    if (string.Equals(varName, "Character", StringComparison.Ordinal) && cursor.CheckSymbol("{"))
                    {
                        ParseCharacterTable(cursor, ir);
                        parsedCharacter = true;
                        continue;
                    }

                    if (TryReadPureSignedNumber(cursor, out double constVal))
                    {
                        ir.Constants[varName] = constVal;
                        continue;
                    }

                    cursor.ConsumeExpression();
                    while (cursor.MatchSymbol(",")) cursor.ConsumeExpression();
                    AddPreludeRaw(ir, cursor, stmtStart, cursor.Index);
                    continue;
                }

                cursor.Expect(LuaTokenKind.Identifier);
                while (cursor.MatchSymbol(",")) cursor.Expect(LuaTokenKind.Identifier);
                if (cursor.MatchSymbol("="))
                {
                    cursor.ConsumeExpression();
                    while (cursor.MatchSymbol(",")) cursor.ConsumeExpression();
                }
                AddPreludeRaw(ir, cursor, stmtStart, cursor.Index);
                continue;
            }

            if (cursor.CheckKeyword("return"))
            {
                cursor.Index++;
                if (cursor.CheckSymbol("{") && !parsedCharacter)
                {
                    ParseCharacterTable(cursor, ir);
                    parsedCharacter = true;
                    continue;
                }

                if (parsedCharacter &&
                    cursor.Check(LuaTokenKind.Identifier, "Character") &&
                    (cursor.Peek(1).Kind == LuaTokenKind.Eof || (cursor.Peek(1).Kind == LuaTokenKind.Symbol && cursor.Peek(1).Value == ";")))
                {
                    cursor.Index++;
                    cursor.SkipSemicolons();
                    continue;
                }

                if (!cursor.IsAtEnd && !cursor.CheckSymbol(";"))
                {
                    cursor.ConsumeExpression();
                    while (cursor.MatchSymbol(",")) cursor.ConsumeExpression();
                }
                AddPreludeRaw(ir, cursor, stmtStart, cursor.Index);
                continue;
            }

            if (cursor.Check(LuaTokenKind.Identifier, "Character") &&
                cursor.Peek(1).Kind == LuaTokenKind.Symbol && cursor.Peek(1).Value == "=")
            {
                cursor.Index += 2;
                if (cursor.CheckSymbol("{"))
                {
                    ParseCharacterTable(cursor, ir);
                    parsedCharacter = true;
                    continue;
                }
            }

            cursor.Index = stmtStart;
            var fallbackParser = new LuaBlockParser(cursor);
            ActionBlock stmtBlock = fallbackParser.ParseSingleStatement();
            if (stmtBlock is RawLuaBlock r && !string.IsNullOrWhiteSpace(r.Source))
                ir.PreludeBlocks.Add(r);
            else if (cursor.Index > stmtStart)
                AddPreludeRaw(ir, cursor, stmtStart, cursor.Index);
            else
                cursor.Index++;
        }

        if (!parsedCharacter)
            throw new FormatException("Could not find 'Character' table in Lua source.");

        return ir;
    }

    private static void ConsumeTopLevelLocalFunction(LuaTokenCursor c)
    {
        c.ExpectKeyword("function");
        c.Expect(LuaTokenKind.Identifier);
        c.ExpectSymbol("(");
        while (!c.IsAtEnd && !c.CheckSymbol(")")) c.Index++;
        c.ExpectSymbol(")");
        c.ConsumeBlockUntil("end");
        c.ExpectKeyword("end");
    }

    private static bool TryReadPureSignedNumber(LuaTokenCursor c, out double val)
    {
        int saved = c.Index;
        if (c.TryReadSignedNumber(out val))
        {
            LuaToken next = c.Current;
            if (!LuaTokenCursor.IsBinaryOperator(next) &&
                !(next.Kind == LuaTokenKind.Symbol && next.Value is "." or ":" or "(" or "["))
                return true;
        }
        c.Index = saved;
        val = 0;
        return false;
    }

    private static void AddPreludeRaw(CharacterIr ir, LuaTokenCursor c, int startTok, int endTok)
    {
        string raw = c.SliceRaw(startTok, endTok);
        if (string.IsNullOrWhiteSpace(raw)) return;
        int startLine = c.Tokens[Math.Clamp(startTok, 0, c.Tokens.Count - 1)].Line;
        int endIdx = Math.Clamp(endTok - 1, 0, c.Tokens.Count - 1);
        string endVal = c.Tokens[endIdx].Value;
        int endLine = c.Tokens[endIdx].Line + (endVal.Split('\n').Length - 1);

        string? markerId = c.TryGetStartMarkerId(startTok);
        ir.PreludeBlocks.Add(new RawLuaBlock
        {
            Id = markerId ?? string.Empty,
            Source = LuaTokenCursor.DedentRawSource(raw),
            StartLine = startLine,
            EndLine = Math.Max(startLine, endLine)
        });
    }

    private static void ParseCharacterTable(LuaTokenCursor c, CharacterIr ir)
    {
        c.ExpectSymbol("{");
        while (!c.IsAtEnd && !c.CheckSymbol("}"))
        {
            string field = LuaCharacterSectionParsers.ReadTableKey(c);
            c.ExpectSymbol("=");

            switch (field)
            {
                case "name":
                    ir.Name = c.Expect(LuaTokenKind.String).Value;
                    break;
                case "description":
                    ir.Description = c.Expect(LuaTokenKind.String).Value.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
                    break;
                case "on_passive":
                    ir.OnPassive = LuaCharacterSectionParsers.ParseFunctionBlock(c, isCustomLogicRoot: false);
                    break;
                case "physics":
                    LuaCharacterSectionParsers.ParsePhysicsTable(c, ir);
                    break;
                case "rendering":
                    LuaCharacterSectionParsers.ParseRenderingTable(c, ir);
                    break;
                case "animations":
                    LuaCharacterSectionParsers.ParseAnimationsTable(c, ir);
                    break;
                case "skills":
                    LuaCharacterSectionParsers.ParseSkillsTable(c, ir);
                    break;
                default:
                    c.ConsumeExpression();
                    break;
            }

            if (!c.MatchSymbol(",") && !c.MatchSymbol(";")) break;
        }
        c.ExpectSymbol("}");
    }
}
