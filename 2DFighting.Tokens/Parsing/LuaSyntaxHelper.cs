using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TwoDFighting.Tokens;

internal sealed class LuaTokenCursor
{
    public string Source { get; }
    public IReadOnlyList<LuaToken> Tokens { get; }
    public int Index { get; set; }

    public LuaTokenCursor(string source, IReadOnlyList<LuaToken> tokens)
    {
        Source = source;
        Tokens = tokens;
    }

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

    public string FormatTokens(int startTokIdx, int endTokIdxExclusive)
    {
        if (startTokIdx >= endTokIdxExclusive) return string.Empty;

        var sb = new StringBuilder();
        LuaToken? prevPrev = null;
        LuaToken? prev = null;

        for (int i = startTokIdx; i < endTokIdxExclusive && i < Tokens.Count; i++)
        {
            LuaToken cur = Tokens[i];
            if (cur.Kind == LuaTokenKind.Eof) break;

            if (prev.HasValue && NeedsSpaceBetween(prevPrev, prev.Value, cur))
            {
                sb.Append(' ');
            }

            if (cur.Kind == LuaTokenKind.String)
            {
                sb.Append(FormatLuaStringLiteral(cur.Value));
            }
            else
            {
                sb.Append(cur.Value);
            }

            prevPrev = prev;
            prev = cur;
        }

        return sb.ToString();
    }

    private static bool NeedsSpaceBetween(LuaToken? prevPrev, LuaToken a, LuaToken b)
    {
        if (a.Kind == LuaTokenKind.Symbol)
        {
            if (a.Value is "." or ":" or "(" or "[" or "#" or "{")
                return b.Value is "}";
            if (a.Value == "-" && IsUnaryMinusContext(prevPrev))
                return false;
            if (a.Value is ",")
                return true;
            if (a.Value is ")" or "]")
                return IsWordLike(b) || b.Value == "{";
            if (IsBinaryOrAssignOp(a.Value))
                return true;
            return false;
        }

        if (b.Kind == LuaTokenKind.Symbol)
        {
            if (b.Value is "." or ":" or "," or ";" or "(" or ")" or "[" or "]")
                return false;
            if (b.Value == "{")
                return a.Kind == LuaTokenKind.Keyword || IsBinaryOrAssignOp(a.Value);
            if (b.Value == "}" || IsBinaryOrAssignOp(b.Value))
                return true;
            return true;
        }

        return true;
    }

    private static bool IsUnaryMinusContext(LuaToken? prevPrev)
    {
        if (!prevPrev.HasValue) return true;
        LuaToken p = prevPrev.Value;
        if (p.Kind == LuaTokenKind.Keyword)
            return p.Value is "return" or "and" or "or" or "not" or "if" or "elseif" or "then" or "do" or "else" or "while" or "until";
        if (p.Kind == LuaTokenKind.Symbol)
            return p.Value is "(" or "[" or "{" or "," or ";" || IsBinaryOrAssignOp(p.Value);
        return false;
    }

    private static bool IsWordLike(LuaToken t) =>
        t.Kind is LuaTokenKind.Identifier or LuaTokenKind.Keyword or LuaTokenKind.Number or LuaTokenKind.String;

    private static bool IsBinaryOrAssignOp(string sym) => sym is
        "+" or "-" or "*" or "/" or "//" or "%" or "^" or ".." or
        "==" or "~=" or "<" or "<=" or ">" or ">=" or "=";

    public static string FormatLuaStringLiteral(string value)
    {
        if (value.Contains('\n', StringComparison.Ordinal))
        {
            int eq = 0;
            while (value.Contains("]" + new string('=', eq) + "]", StringComparison.Ordinal))
            {
                eq++;
            }
            string eqStr = new string('=', eq);
            return $"[{eqStr}[\n{value}]{eqStr}]";
        }

        var sb = new StringBuilder(value.Length + 2);
        sb.Append('"');
        foreach (char c in value)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\a': sb.Append("\\a"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\v': sb.Append("\\v"); break;
                default: sb.Append(c); break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    public static bool TryParseDouble(string text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    public bool TryReadSignedNumber(out double value)
    {
        int saved = Index;
        double sign = 1.0;
        if (MatchSymbol("-")) sign = -1.0;
        else if (MatchSymbol("+")) sign = 1.0;

        if (Check(LuaTokenKind.Number) && TryParseDouble(Current.Value, out double raw))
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
        if (MatchKeyword("true"))
        {
            value = true;
            return true;
        }
        if (MatchKeyword("false"))
        {
            value = false;
            return true;
        }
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
        {
            Index++;
        }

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
            ConsumeParenthesized();
            ConsumePrefixSuffixes();
            return;
        }

        if (Check(LuaTokenKind.Number) || Check(LuaTokenKind.String) ||
            CheckKeyword("nil") || CheckKeyword("true") || CheckKeyword("false") || CheckSymbol("..."))
        {
            Index++;
            if (Tokens[Math.Max(0, Index - 1)].Kind == LuaTokenKind.String)
            {
                // Lua strings can theoretically have suffixes if parenthesized, not bare.
            }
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
            if (MatchSymbol("."))
            {
                Expect(LuaTokenKind.Identifier);
                continue;
            }
            if (MatchSymbol("["))
            {
                ConsumeExpression();
                ExpectSymbol("]");
                continue;
            }
            if (MatchSymbol(":"))
            {
                Expect(LuaTokenKind.Identifier);
                ConsumeCallArgs();
                continue;
            }
            if (CheckSymbol("(") || CheckSymbol("{") || Check(LuaTokenKind.String))
            {
                ConsumeCallArgs();
                continue;
            }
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

        if (CheckSymbol("{"))
        {
            ConsumeTableConstructor();
            return;
        }

        if (Check(LuaTokenKind.String))
        {
            Index++;
            return;
        }

        LuaToken t = Current;
        throw new FormatException($"Expected function arguments at line {t.Line}, found '{t.Value}'.");
    }

    private void ConsumeParenthesized()
    {
        ExpectSymbol("(");
        ConsumeExpression();
        ExpectSymbol(")");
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
        while (!IsAtEnd && !CheckSymbol(")"))
        {
            Index++;
        }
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
                {
                    return;
                }

                if (t.Value is "for" or "while")
                {
                    depth++;
                    loopHeadersWaitingDo++;
                }
                else if (t.Value == "do")
                {
                    if (loopHeadersWaitingDo > 0)
                        loopHeadersWaitingDo--;
                    else
                        depth++;
                }
                else if (t.Value is "if" or "function" or "repeat")
                {
                    depth++;
                }
                else if (t.Value is "end" or "until")
                {
                    depth = Math.Max(0, depth - 1);
                }
            }
            Index++;
        }
    }

    public static bool IsBinaryOperator(LuaToken t)
    {
        if (t.Kind == LuaTokenKind.Keyword)
        {
            return t.Value is "and" or "or";
        }
        if (t.Kind == LuaTokenKind.Symbol)
        {
            return t.Value is "+" or "-" or "*" or "/" or "//" or "%" or "^" or ".." or
                "==" or "~=" or "<" or "<=" or ">" or ">=";
        }
        return false;
    }

    public static string DedentRawSource(string raw)
    {
        string normalized = raw.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal).Trim('\n');
        string[] lines = normalized.Split('\n');
        if (lines.Length <= 1) return normalized.Trim();

        int minIndent = int.MaxValue;
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            int spaces = 0;
            while (spaces < lines[i].Length && lines[i][spaces] == ' ') spaces++;
            if (spaces < minIndent) minIndent = spaces;
        }

        if (minIndent == int.MaxValue || minIndent == 0)
        {
            lines[0] = lines[0].TrimStart();
            return string.Join("\n", lines);
        }

        var sb = new StringBuilder();
        sb.Append(lines[0].TrimStart());
        for (int i = 1; i < lines.Length; i++)
        {
            sb.Append('\n');
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            sb.Append(lines[i].Length >= minIndent ? lines[i].Substring(minIndent) : lines[i].TrimStart());
        }
        return sb.ToString();
    }
}
