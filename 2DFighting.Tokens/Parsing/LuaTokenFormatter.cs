using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TwoDFighting.Tokens;

internal static class LuaTokenFormatter
{
    public static string FormatTokens(IReadOnlyList<LuaToken> tokens, int startTokIdx, int endTokIdxExclusive)
    {
        if (startTokIdx >= endTokIdxExclusive) return string.Empty;

        var sb = new StringBuilder();
        LuaToken? prevPrev = null;
        LuaToken? prev = null;

        for (int i = startTokIdx; i < endTokIdxExclusive && i < tokens.Count; i++)
        {
            LuaToken cur = tokens[i];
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
                return IsWordLike(b) || b.Value is "{" or "}" || IsBinaryOrAssignOp(b.Value);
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

    public static bool IsBinaryOrAssignOp(string sym) => sym is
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

    public static bool TryParseDouble(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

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
