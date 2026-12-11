using System;
using System.Collections.Generic;
using System.Globalization;

namespace TwoDFighting.Tokens;

internal sealed class LuaTokenCursor
{
    public string Source { get; }
    public IReadOnlyList<LuaToken> Tokens { get; }
    public IReadOnlyList<LuaBlockMarker> Markers { get; }
    public int Index { get; set; }

    private readonly Dictionary<int, string> _startMarkerByToken = new();

    public LuaTokenCursor(string source, IReadOnlyList<LuaToken> tokens, IReadOnlyList<LuaBlockMarker>? markers = null)
    {
        Source = source;
        Tokens = tokens;
        Markers = markers ?? Array.Empty<LuaBlockMarker>();
        for (int i = 0; i < Markers.Count; i++)
        {
            if (Markers[i].IsStart)
            {
                _startMarkerByToken[Markers[i].TokenIndex] = Markers[i].Id;
            }
        }
    }

    public string? TryGetStartMarkerId(int tokenIndex) =>
        _startMarkerByToken.TryGetValue(tokenIndex, out string? id) ? id : null;

    public LuaToken Current => Index < Tokens.Count ? Tokens[Index] : Tokens[^1];

    public LuaToken Peek(int offset = 0)
    {
        int i = Index + offset;
        return i >= 0 && i < Tokens.Count ? Tokens[i] : Tokens[^1];
    }

    public bool IsAtEnd => Current.Kind == LuaTokenKind.Eof;

    public bool Check(LuaTokenKind kind, string? value = null)
    {
        LuaToken t = Current;
        if (t.Kind != kind) return false;
        return value == null || string.Equals(t.Value, value, StringComparison.Ordinal);
    }

    public bool CheckKeyword(string kw) => Check(LuaTokenKind.Keyword, kw);
    public bool CheckSymbol(string sym) => Check(LuaTokenKind.Symbol, sym);

    public bool MatchKeyword(string kw)
    {
        if (!CheckKeyword(kw)) return false;
        Index++;
        return true;
    }

    public bool MatchSymbol(string sym)
    {
        if (!CheckSymbol(sym)) return false;
        Index++;
        return true;
    }

    public LuaToken Expect(LuaTokenKind kind, string? value = null)
    {
        LuaToken t = Current;
        if (!Check(kind, value))
        {
            throw new FormatException($"Expected {kind} '{value ?? "*"}' at line {t.Line}, found {t.Kind} '{t.Value}'.");
        }
        Index++;
        return t;
    }

    public LuaToken ExpectKeyword(string kw) => Expect(LuaTokenKind.Keyword, kw);
    public LuaToken ExpectSymbol(string sym) => Expect(LuaTokenKind.Symbol, sym);

    public void SkipSemicolons()
    {
        while (MatchSymbol(";")) { }
    }

    public string SliceRaw(int startTokIdx, int endTokIdxExclusive)
    {
        if (startTokIdx >= endTokIdxExclusive || startTokIdx < 0 || startTokIdx >= Tokens.Count)
            return string.Empty;

        int firstOffset = Tokens[startTokIdx].StartOffset;
        int lastOffset = Tokens[Math.Min(endTokIdxExclusive - 1, Tokens.Count - 1)].EndOffset;
        if (lastOffset <= firstOffset) return string.Empty;

        return Source.Substring(firstOffset, lastOffset - firstOffset);
    }

    public string FormatTokens(int startTokIdx, int endTokIdxExclusive) =>
        LuaTokenFormatter.FormatTokens(Tokens, startTokIdx, endTokIdxExclusive);

    public static string FormatLuaStringLiteral(string value) => LuaTokenFormatter.FormatLuaStringLiteral(value);
    public static string DedentRawSource(string raw) => LuaTokenFormatter.DedentRawSource(raw);

    public bool TryReadSignedNumber(out double value)
    {
        int saved = Index;
        double sign = 1.0;
        if (MatchSymbol("-")) sign = -1.0;
        else if (MatchSymbol("+")) sign = 1.0;

        if (Check(LuaTokenKind.Number) && LuaTokenFormatter.TryParseDouble(Current.Value, out double raw))
        {
            Index++;
            value = sign * raw;
            return true;
        }

        Index = saved;
        value = 0;
        return false;
    }

    public bool TryReadBool(out bool value)
    {
        if (MatchKeyword("true")) { value = true; return true; }
        if (MatchKeyword("false")) { value = false; return true; }
        value = false;
        return false;
    }

    public (int Start, int End) ReadExpressionRange()
    {
        int start = Index;
        ConsumeExpression();
        return (start, Index);
    }

    public string ReadExpressionFormatted()
    {
        var (s, e) = ReadExpressionRange();
        return FormatTokens(s, e);
    }

    public void ConsumeExpression()
    {
        ConsumeUnaryOrSimple();
        while (IsBinaryOperator(Current))
        {
            Index++;
            ConsumeUnaryOrSimple();
        }
    }

    private void ConsumeUnaryOrSimple()
    {
        while (CheckKeyword("not") || CheckSymbol("-") || CheckSymbol("#"))
            Index++;

        if (CheckKeyword("function"))
        {
            ConsumeFunctionBody();
            ConsumePrefixSuffixes();
            return;
        }

        if (CheckSymbol("{"))
        {
            ConsumeTableConstructor();
            ConsumePrefixSuffixes();
            return;
        }

        if (CheckSymbol("("))
        {
            ExpectSymbol("(");
            ConsumeExpression();
            ExpectSymbol(")");
            ConsumePrefixSuffixes();
            return;
        }

        if (Check(LuaTokenKind.Number) || Check(LuaTokenKind.String) ||
            CheckKeyword("nil") || CheckKeyword("true") || CheckKeyword("false") || CheckSymbol("..."))
        {
            Index++;
            return;
        }

        if (Check(LuaTokenKind.Identifier))
        {
            Index++;
            ConsumePrefixSuffixes();
            return;
        }

        LuaToken t = Current;
        throw new FormatException($"Unexpected token '{t.Value}' ({t.Kind}) while parsing expression at line {t.Line}.");
    }

    public void ConsumePrefixSuffixes()
    {
        while (!IsAtEnd)
        {
            if (MatchSymbol(".")) { Expect(LuaTokenKind.Identifier); continue; }
            if (MatchSymbol("[")) { ConsumeExpression(); ExpectSymbol("]"); continue; }
            if (MatchSymbol(":")) { Expect(LuaTokenKind.Identifier); ConsumeCallArgs(); continue; }
            if (CheckSymbol("(") || CheckSymbol("{") || Check(LuaTokenKind.String)) { ConsumeCallArgs(); continue; }
            break;
        }
    }

    private void ConsumeCallArgs()
    {
        if (MatchSymbol("("))
        {
            if (!CheckSymbol(")"))
            {
                while (!IsAtEnd)
                {
                    ConsumeExpression();
                    if (!MatchSymbol(",")) break;
                }
            }
            ExpectSymbol(")");
            return;
        }

        if (CheckSymbol("{")) { ConsumeTableConstructor(); return; }
        if (Check(LuaTokenKind.String)) { Index++; return; }

        LuaToken t = Current;
        throw new FormatException($"Expected function arguments at line {t.Line}, found '{t.Value}'.");
    }

    public void ConsumeTableConstructor()
    {
        ExpectSymbol("{");
        while (!IsAtEnd && !CheckSymbol("}"))
        {
            if (MatchSymbol("["))
            {
                ConsumeExpression();
                ExpectSymbol("]");
                ExpectSymbol("=");
                ConsumeExpression();
            }
            else if (Check(LuaTokenKind.Identifier) && Peek(1).Kind == LuaTokenKind.Symbol && Peek(1).Value == "=")
            {
                Index += 2;
                ConsumeExpression();
            }
            else
            {
                ConsumeExpression();
            }

            if (!MatchSymbol(",") && !MatchSymbol(";"))
                break;
        }
        ExpectSymbol("}");
    }

    public void ConsumeFunctionBody()
    {
        ExpectKeyword("function");
        ExpectSymbol("(");
        while (!IsAtEnd && !CheckSymbol(")")) Index++;
        ExpectSymbol(")");
        ConsumeBlockUntil("end");
        ExpectKeyword("end");
    }

    public void ConsumeBlockUntil(params string[] stopKeywords)
    {
        var stopSet = new HashSet<string>(stopKeywords, StringComparer.Ordinal);
        int depth = 0;
        int loopHeadersWaitingDo = 0;

        while (!IsAtEnd)
        {
            LuaToken t = Current;
            if (t.Kind == LuaTokenKind.Keyword)
            {
                if (depth == 0 && stopSet.Contains(t.Value))
                    return;

                if (t.Value is "for" or "while") { depth++; loopHeadersWaitingDo++; }
                else if (t.Value == "do")
                {
                    if (loopHeadersWaitingDo > 0) loopHeadersWaitingDo--;
                    else depth++;
                }
                else if (t.Value is "if" or "function" or "repeat") depth++;
                else if (t.Value is "end" or "until") depth = Math.Max(0, depth - 1);
            }
            Index++;
        }
    }

    public static bool IsBinaryOperator(LuaToken t)
    {
        if (t.Kind == LuaTokenKind.Keyword) return t.Value is "and" or "or";
        if (t.Kind == LuaTokenKind.Symbol)
        {
            return t.Value is "+" or "-" or "*" or "/" or "//" or "%" or "^" or ".." or
                "==" or "~=" or "<" or "<=" or ">" or ">=";
        }
        return false;
    }

    public bool TryMatchFrameEquals(int s, int e, out string? frameVar, out int frame)
    {
        frameVar = null;
        frame = 0;
        if (e - s == 3 &&
            Tokens[s].Kind == LuaTokenKind.Identifier &&
            Tokens[s + 1].Kind == LuaTokenKind.Symbol && Tokens[s + 1].Value == "==" &&
            Tokens[s + 2].Kind == LuaTokenKind.Number &&
            int.TryParse(Tokens[s + 2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out frame))
        {
            frameVar = Tokens[s].Value;
            return true;
        }
        return false;
    }

    public bool TryMatchFrameRange(int s, int e, out OnFrameRangeBlock? block, List<ActionBlock> body)
    {
        block = null;
        int len = e - s;
        if (len == 3 &&
            Tokens[s].Kind == LuaTokenKind.Identifier &&
            Tokens[s + 1].Kind == LuaTokenKind.Symbol &&
            Tokens[s + 2].Kind == LuaTokenKind.Number &&
            int.TryParse(Tokens[s + 2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
        {
            string fv = Tokens[s].Value;
            string op = Tokens[s + 1].Value;
            if (op == "<=") { block = new OnFrameRangeBlock { FrameVar = fv, EndFrame = n, Body = body }; return true; }
            if (op == ">=") { block = new OnFrameRangeBlock { FrameVar = fv, StartFrame = n, Body = body }; return true; }
            if (op == ">") { block = new OnFrameRangeBlock { FrameVar = fv, StartFrame = n, StartExclusive = true, Body = body }; return true; }
        }

        if (len == 7 &&
            Tokens[s].Kind == LuaTokenKind.Identifier &&
            Tokens[s + 1].Kind == LuaTokenKind.Symbol && (Tokens[s + 1].Value is ">=" or ">") &&
            Tokens[s + 2].Kind == LuaTokenKind.Number &&
            Tokens[s + 3].Kind == LuaTokenKind.Keyword && Tokens[s + 3].Value == "and" &&
            Tokens[s + 4].Kind == LuaTokenKind.Identifier &&
            string.Equals(Tokens[s].Value, Tokens[s + 4].Value, StringComparison.Ordinal) &&
            Tokens[s + 5].Kind == LuaTokenKind.Symbol && Tokens[s + 5].Value == "<=" &&
            Tokens[s + 6].Kind == LuaTokenKind.Number &&
            int.TryParse(Tokens[s + 2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int startF) &&
            int.TryParse(Tokens[s + 6].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int endF))
        {
            block = new OnFrameRangeBlock
            {
                FrameVar = Tokens[s].Value,
                StartFrame = startF,
                EndFrame = endF,
                StartExclusive = Tokens[s + 1].Value == ">",
                Body = body
            };
            return true;
        }

        return false;
    }
}
