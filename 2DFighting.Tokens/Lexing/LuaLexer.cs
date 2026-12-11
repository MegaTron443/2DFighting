using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TwoDFighting.Tokens;

public enum LuaTokenKind
{
    Identifier,
    Keyword,
    Number,
    String,
    Symbol,
    Eof
}

public readonly record struct LuaToken(
    LuaTokenKind Kind,
    string Value,
    int Line,
    int StartOffset,
    int EndOffset);

public readonly record struct LuaBlockMarker(
    int TokenIndex,
    bool IsStart,
    string Id,
    string VisualBlockType);

public sealed class LuaLexer
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "and", "break", "do", "else", "elseif", "end", "false", "for",
        "function", "goto", "if", "in", "local", "nil", "not", "or",
        "repeat", "return", "then", "true", "until", "while"
    };

    private readonly string _src;
    private int _pos;
    private int _line = 1;

    public string Source => _src;
    public List<LuaBlockMarker> Markers { get; } = new();

    public LuaLexer(string source)
    {
        _src = (source ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
    }

    public List<LuaToken> Tokenize()
    {
        var tokens = new List<LuaToken>();

        while (_pos < _src.Length)
        {
            char c = _src[_pos];

            if (char.IsWhiteSpace(c))
            {
                Advance();
                continue;
            }

            if (c == '-' && Peek(1) == '-')
            {
                SkipComment(tokens.Count);
                continue;
            }

            int start = _pos;
            int line = _line;

            if (c == '[')
            {
                int eqCount = MatchLongBracketOpen(_pos);
                if (eqCount >= 0)
                {
                    string strVal = ReadLongString(eqCount);
                    tokens.Add(new LuaToken(LuaTokenKind.String, strVal, line, start, _pos));
                    continue;
                }
            }

            if (c == '"' || c == '\'')
            {
                string strVal = ReadQuotedString(c);
                tokens.Add(new LuaToken(LuaTokenKind.String, strVal, line, start, _pos));
                continue;
            }

            if (char.IsDigit(c) || (c == '.' && char.IsDigit(Peek(1))))
            {
                string num = ReadNumber();
                tokens.Add(new LuaToken(LuaTokenKind.Number, num, line, start, _pos));
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                string ident = ReadIdentifier();
                LuaTokenKind kind = Keywords.Contains(ident) ? LuaTokenKind.Keyword : LuaTokenKind.Identifier;
                tokens.Add(new LuaToken(kind, ident, line, start, _pos));
                continue;
            }

            string sym = ReadSymbol();
            tokens.Add(new LuaToken(LuaTokenKind.Symbol, sym, line, start, _pos));
        }

        tokens.Add(new LuaToken(LuaTokenKind.Eof, string.Empty, _line, _src.Length, _src.Length));
        return tokens;
    }

    private char Peek(int offset = 0)
    {
        int idx = _pos + offset;
        return idx >= 0 && idx < _src.Length ? _src[idx] : '\0';
    }

    private char Advance()
    {
        char c = _src[_pos++];
        if (c == '\n')
        {
            _line++;
        }
        return c;
    }

    private int MatchLongBracketOpen(int index)
    {
        if (index >= _src.Length || _src[index] != '[')
            return -1;

        int i = index + 1;
        int eq = 0;
        while (i < _src.Length && _src[i] == '=')
        {
            eq++;
            i++;
        }

        return i < _src.Length && _src[i] == '[' ? eq : -1;
    }

    private void SkipComment(int currentTokenIndex)
    {
        Advance(); // -
        Advance(); // -

        int eqCount = MatchLongBracketOpen(_pos);
        if (eqCount >= 0)
        {
            _ = ReadLongString(eqCount);
            return;
        }

        int lineStart = _pos;
        while (_pos < _src.Length && _src[_pos] != '\n')
        {
            Advance();
        }

        string commentText = _src.Substring(lineStart, _pos - lineStart).Trim();
        TryRecordMarker(commentText, currentTokenIndex);
    }

    private void TryRecordMarker(string commentText, int tokenIndex)
    {
        bool isStart;
        string rest;
        if (commentText.StartsWith("START ID:", StringComparison.Ordinal))
        {
            isStart = true;
            rest = commentText.Substring("START ID:".Length);
        }
        else if (commentText.StartsWith("END ID:", StringComparison.Ordinal))
        {
            isStart = false;
            rest = commentText.Substring("END ID:".Length);
        }
        else
        {
            return;
        }

        int vbIdx = rest.IndexOf("VisualBlock:", StringComparison.Ordinal);
        string id = vbIdx >= 0 ? rest.Substring(0, vbIdx).Trim() : rest.Trim();
        string vbType = vbIdx >= 0 ? rest.Substring(vbIdx + "VisualBlock:".Length).Trim() : string.Empty;
        if (id.Length > 0)
        {
            Markers.Add(new LuaBlockMarker(tokenIndex, isStart, id, vbType));
        }
    }

    private string ReadLongString(int eqCount)
    {
        Advance(); // [
        for (int i = 0; i < eqCount; i++) Advance();
        Advance(); // [

        if (_pos < _src.Length && _src[_pos] == '\n')
        {
            Advance(); // Lua strips the first newline immediately after [[
        }

        var sb = new StringBuilder();
        while (_pos < _src.Length)
        {
            if (_src[_pos] == ']')
            {
                int closeCheck = _pos + 1;
                int eq = 0;
                while (eq < eqCount && closeCheck < _src.Length && _src[closeCheck] == '=')
                {
                    eq++;
                    closeCheck++;
                }

                if (eq == eqCount && closeCheck < _src.Length && _src[closeCheck] == ']')
                {
                    for (int k = 0; k < eqCount + 2; k++) Advance();
                    return sb.ToString();
                }
            }

            sb.Append(Advance());
        }

        return sb.ToString();
    }

    private string ReadQuotedString(char quote)
    {
        Advance(); // opening quote
        var sb = new StringBuilder();

        while (_pos < _src.Length)
        {
            char c = Advance();
            if (c == quote)
            {
                return sb.ToString();
            }

            if (c == '\\' && _pos < _src.Length)
            {
                char esc = Advance();
                switch (esc)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'a': sb.Append('\a'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'v': sb.Append('\v'); break;
                    case '\\': sb.Append('\\'); break;
                    case '"': sb.Append('"'); break;
                    case '\'': sb.Append('\''); break;
                    case '\n': sb.Append('\n'); break;
                    case 'z':
                        while (_pos < _src.Length && char.IsWhiteSpace(_src[_pos]))
                        {
                            Advance();
                        }
                        break;
                    case 'x':
                        if (_pos + 1 < _src.Length &&
                            int.TryParse(_src.AsSpan(_pos, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexVal))
                        {
                            Advance();
                            Advance();
                            sb.Append((char)hexVal);
                        }
                        break;
                    default:
                        if (char.IsDigit(esc))
                        {
                            int val = esc - '0';
                            for (int d = 0; d < 2 && _pos < _src.Length && char.IsDigit(_src[_pos]); d++)
                            {
                                val = val * 10 + (Advance() - '0');
                            }
                            sb.Append((char)val);
                        }
                        else
                        {
                            sb.Append(esc);
                        }
                        break;
                }
                continue;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private string ReadNumber()
    {
        int start = _pos;
        if (Peek() == '0' && (Peek(1) == 'x' || Peek(1) == 'X'))
        {
            Advance();
            Advance();
            while (_pos < _src.Length && Uri.IsHexDigit(_src[_pos]))
            {
                Advance();
            }
            return _src.Substring(start, _pos - start);
        }

        while (_pos < _src.Length && char.IsDigit(_src[_pos]))
        {
            Advance();
        }

        if (_pos < _src.Length && _src[_pos] == '.' && Peek(1) != '.')
        {
            Advance();
            while (_pos < _src.Length && char.IsDigit(_src[_pos]))
            {
                Advance();
            }
        }

        if (_pos < _src.Length && (_src[_pos] == 'e' || _src[_pos] == 'E'))
        {
            Advance();
            if (_pos < _src.Length && (_src[_pos] == '+' || _src[_pos] == '-'))
            {
                Advance();
            }
            while (_pos < _src.Length && char.IsDigit(_src[_pos]))
            {
                Advance();
            }
        }

        return _src.Substring(start, _pos - start);
    }

    private string ReadIdentifier()
    {
        int start = _pos;
        while (_pos < _src.Length && (char.IsLetterOrDigit(_src[_pos]) || _src[_pos] == '_'))
        {
            Advance();
        }
        return _src.Substring(start, _pos - start);
    }

    private string ReadSymbol()
    {
        char c = Peek();
        char next = Peek(1);
        char third = Peek(2);

        if (c == '.' && next == '.' && third == '.')
        {
            Advance(); Advance(); Advance();
            return "...";
        }

        if ((c == '=' && next == '=') ||
            (c == '~' && next == '=') ||
            (c == '<' && next == '=') ||
            (c == '>' && next == '=') ||
            (c == '.' && next == '.') ||
            (c == ':' && next == ':') ||
            (c == '/' && next == '/'))
        {
            Advance(); Advance();
            return _src.Substring(_pos - 2, 2);
        }

        Advance();
        return c.ToString();
    }
}
