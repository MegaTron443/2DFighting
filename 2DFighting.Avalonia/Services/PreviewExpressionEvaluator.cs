using System;
using System.Collections.Generic;
using System.Globalization;

namespace TwoDFighting.Avalonia.Services;

/// <summary>
/// Evaluates lightweight Lua numeric expressions, boolean conditions, and local variable assignments
/// for live Avalonia skill preview scrubbing without requiring a running simulation tick.
/// </summary>
public static class PreviewExpressionEvaluator
{
    public static double TryEvalNumber(
        string? expr,
        IReadOnlyDictionary<string, double> vars,
        double fallback,
        bool facingRight = true)
    {
        if (string.IsNullOrWhiteSpace(expr)) return fallback;
        try
        {
            var parser = new Parser(expr, vars, facingRight);
            double res = parser.ParseOr();
            return parser.IsAtEnd && !double.IsNaN(res) && !double.IsInfinity(res) ? res : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    public static bool TryEvalCondition(
        string? expr,
        IReadOnlyDictionary<string, double> vars,
        bool facingRight = true)
    {
        if (string.IsNullOrWhiteSpace(expr)) return false;
        try
        {
            var parser = new Parser(expr, vars, facingRight);
            double res = parser.ParseOr();
            return parser.IsAtEnd && !double.IsNaN(res) && Math.Abs(res) > 1e-9;
        }
        catch
        {
            return false;
        }
    }

    public static void TryApplySimpleAssignments(
        string? rawSource,
        Dictionary<string, double> vars,
        bool facingRight = true)
    {
        if (string.IsNullOrWhiteSpace(rawSource)) return;
        string[] lines = rawSource.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n', ';');
        foreach (string rawLine in lines)
        {
            string line = rawLine;
            int commentIdx = line.IndexOf("--", StringComparison.Ordinal);
            if (commentIdx >= 0) line = line[..commentIdx];
            line = line.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.StartsWith("local ", StringComparison.Ordinal))
                line = line[6..].TrimStart();

            int eqIdx = FindSingleEquals(line);
            if (eqIdx <= 0) continue;

            string lhs = line[..eqIdx].Trim();
            string rhs = line[(eqIdx + 1)..].Trim();
            if (!IsValidSimpleIdentifier(lhs) || string.IsNullOrEmpty(rhs)) continue;

            double val = TryEvalNumber(rhs, vars, double.NaN, facingRight);
            if (!double.IsNaN(val) && !double.IsInfinity(val))
                vars[lhs] = val;
        }
    }

    private static int FindSingleEquals(string line)
    {
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] != '=') continue;
            char prev = i > 0 ? line[i - 1] : '\0';
            char next = i + 1 < line.Length ? line[i + 1] : '\0';
            if (prev is '=' or '<' or '>' or '~' || next == '=') continue;
            return i;
        }
        return -1;
    }

    private static bool IsValidSimpleIdentifier(string s)
    {
        if (string.IsNullOrEmpty(s) || (!char.IsLetter(s[0]) && s[0] != '_')) return false;
        for (int i = 1; i < s.Length; i++)
        {
            if (!char.IsLetterOrDigit(s[i]) && s[i] != '_') return false;
        }
        return true;
    }

    private sealed class Parser
    {
        private readonly string _s;
        private readonly IReadOnlyDictionary<string, double> _vars;
        private readonly bool _facingRight;
        private int _i;

        public Parser(string s, IReadOnlyDictionary<string, double> vars, bool facingRight)
        {
            _s = s;
            _vars = vars;
            _facingRight = facingRight;
        }

        public bool IsAtEnd
        {
            get
            {
                SkipWs();
                return _i >= _s.Length;
            }
        }

        public double ParseOr()
        {
            double left = ParseAnd();
            while (MatchKeyword("or"))
            {
                double right = ParseAnd();
                left = (Math.Abs(left) > 1e-9 || Math.Abs(right) > 1e-9) ? 1.0 : 0.0;
            }
            return left;
        }

        private double ParseAnd()
        {
            double left = ParseComparison();
            while (MatchKeyword("and"))
            {
                double right = ParseComparison();
                left = (Math.Abs(left) > 1e-9 && Math.Abs(right) > 1e-9) ? 1.0 : 0.0;
            }
            return left;
        }

        private double ParseComparison()
        {
            double left = ParseAddSub();
            SkipWs();
            if (MatchOp("==")) return Math.Abs(left - ParseAddSub()) < 1e-6 ? 1.0 : 0.0;
            if (MatchOp("~=")) return Math.Abs(left - ParseAddSub()) >= 1e-6 ? 1.0 : 0.0;
            if (MatchOp("<=")) return left <= ParseAddSub() + 1e-9 ? 1.0 : 0.0;
            if (MatchOp(">=")) return left >= ParseAddSub() - 1e-9 ? 1.0 : 0.0;
            if (MatchOp("<")) return left < ParseAddSub() ? 1.0 : 0.0;
            if (MatchOp(">")) return left > ParseAddSub() ? 1.0 : 0.0;
            return left;
        }

        private double ParseAddSub()
        {
            double val = ParseMulDiv();
            while (true)
            {
                SkipWs();
                if (_i < _s.Length && _s[_i] == '+') { _i++; val += ParseMulDiv(); }
                else if (_i < _s.Length && _s[_i] == '-') { _i++; val -= ParseMulDiv(); }
                else return val;
            }
        }

        private double ParseMulDiv()
        {
            double val = ParseUnary();
            while (true)
            {
                SkipWs();
                if (_i < _s.Length && _s[_i] == '*') { _i++; val *= ParseUnary(); }
                else if (_i < _s.Length && _s[_i] == '/')
                {
                    _i++;
                    double d = ParseUnary();
                    val = Math.Abs(d) < 1e-9 ? 0.0 : val / d;
                }
                else return val;
            }
        }

        private double ParseUnary()
        {
            SkipWs();
            if (MatchKeyword("not")) return Math.Abs(ParseUnary()) < 1e-9 ? 1.0 : 0.0;
            if (_i < _s.Length && _s[_i] == '-') { _i++; return -ParseUnary(); }
            if (_i < _s.Length && _s[_i] == '+') { _i++; return ParseUnary(); }
            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            SkipWs();
            if (_i >= _s.Length) throw new FormatException();

            if (_s[_i] == '(')
            {
                _i++;
                double v = ParseOr();
                SkipWs();
                if (_i >= _s.Length || _s[_i] != ')') throw new FormatException();
                _i++;
                return v;
            }

            if (char.IsDigit(_s[_i]) || _s[_i] == '.')
            {
                int start = _i;
                while (_i < _s.Length && (char.IsDigit(_s[_i]) || _s[_i] == '.')) _i++;
                return double.Parse(_s.AsSpan(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            if (char.IsLetter(_s[_i]) || _s[_i] == '_')
            {
                int start = _i;
                while (_i < _s.Length && (char.IsLetterOrDigit(_s[_i]) || _s[_i] == '_' || _s[_i] == '.')) _i++;
                string ident = _s.Substring(start, _i - start);

                SkipWs();
                if (_i < _s.Length && _s[_i] == '(')
                {
                    _i++;
                    var args = new List<double>();
                    SkipWs();
                    if (_i < _s.Length && _s[_i] != ')')
                    {
                        while (true)
                        {
                            args.Add(ParseOr());
                            SkipWs();
                            if (_i < _s.Length && _s[_i] == ',') { _i++; continue; }
                            break;
                        }
                    }
                    SkipWs();
                    if (_i >= _s.Length || _s[_i] != ')') throw new FormatException();
                    _i++;
                    return EvalFunc(ident, args);
                }

                if (string.Equals(ident, "true", StringComparison.OrdinalIgnoreCase)) return 1.0;
                if (string.Equals(ident, "false", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ident, "nil", StringComparison.OrdinalIgnoreCase)) return 0.0;
                if (_vars.TryGetValue(ident, out double v)) return v;

                throw new FormatException();
            }

            throw new FormatException();
        }

        private double EvalFunc(string fn, List<double> args) => fn switch
        {
            "Clamp" when args.Count == 3 => Math.Clamp(args[0], args[1], args[2]),
            "SmoothStep" when args.Count == 1 => SmoothStep(args[0]),
            "Lerp" when args.Count == 3 => args[0] + (args[1] - args[0]) * Math.Clamp(args[2], 0.0, 1.0),
            "FacingDir" => _facingRight ? 1.0 : -1.0,
            "math.abs" when args.Count == 1 => Math.Abs(args[0]),
            "math.min" when args.Count == 2 => Math.Min(args[0], args[1]),
            "math.max" when args.Count == 2 => Math.Max(args[0], args[1]),
            "math.sin" when args.Count == 1 => Math.Sin(args[0]),
            "math.cos" when args.Count == 1 => Math.Cos(args[0]),
            "math.floor" when args.Count == 1 => Math.Floor(args[0]),
            "math.ceil" when args.Count == 1 => Math.Ceiling(args[0]),
            "math.sqrt" when args.Count == 1 => Math.Sqrt(Math.Max(0.0, args[0])),
            _ => throw new FormatException()
        };

        private static double SmoothStep(double t)
        {
            double c = Math.Clamp(t, 0.0, 1.0);
            return c * c * (3.0 - 2.0 * c);
        }

        private bool MatchKeyword(string kw)
        {
            SkipWs();
            if (_i + kw.Length > _s.Length) return false;
            if (!string.Equals(_s.Substring(_i, kw.Length), kw, StringComparison.Ordinal)) return false;
            int after = _i + kw.Length;
            if (after < _s.Length && (char.IsLetterOrDigit(_s[after]) || _s[after] == '_')) return false;
            _i = after;
            return true;
        }

        private bool MatchOp(string op)
        {
            if (_i + op.Length > _s.Length) return false;
            if (!string.Equals(_s.Substring(_i, op.Length), op, StringComparison.Ordinal)) return false;
            _i += op.Length;
            return true;
        }

        private void SkipWs()
        {
            while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
        }
    }
}
