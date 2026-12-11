using System;
using System.Collections.Generic;

namespace TwoDFighting.Tokens;

internal sealed record LuaStatementEntry(
    ActionBlock? Block,
    string? TeleportTarget,
    string? TeleportX,
    string? TeleportY,
    string? SavePrevTarget,
    string? ZeroVelTarget,
    int StartTok,
    int EndTok);

internal sealed class LuaCallClassifier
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
    private readonly Func<ActionBlock, int, int, LuaStatementEntry> _wrap;

    public LuaCallClassifier(LuaTokenCursor cursor, Func<ActionBlock, int, int, LuaStatementEntry> wrap)
    {
        _c = cursor;
        _wrap = wrap;
    }

    public bool TryParseTeleportPositionAssign(int lhsStart, int lhsEnd, int rhsStart, int rhsEnd,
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

    public bool TryParseSetCustomData(int lhsStart, int lhsEnd, int rhsStart, int rhsEnd, out SetCustomDataBlock? block)
    {
        block = null;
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

    public LuaStatementEntry? ClassifyCallStatement(int start, int end)
    {
        if (TryExtractMethodCallArgs(start, end, out string? target, out string? methodName, out List<(int S, int E)>? mArgs))
            return ClassifyMethodCall(start, end, target!, methodName!, mArgs!);

        if (TryExtractGlobalCallArgs(start, end, out string? fnName, out List<(int S, int E)>? gArgs))
            return ClassifyGlobalCall(start, end, fnName!, gArgs!);

        return null;
    }

    private LuaStatementEntry? ClassifyMethodCall(int start, int end, string target, string methodName, List<(int S, int E)> mArgs)
    {
        if (methodName == "SavePreviousState" && mArgs.Count == 0)
            return new LuaStatementEntry(null, null, null, null, target, null, start, end);

        if (methodName == "SetVelocity" && mArgs.Count == 2)
        {
            string vx = _c.FormatTokens(mArgs[0].S, mArgs[0].E);
            string vy = _c.FormatTokens(mArgs[1].S, mArgs[1].E);
            bool isZero = vx == "0" && vy == "0";
            var block = new SetVelocityBlock { Target = target, Vx = vx, Vy = vy };
            return new LuaStatementEntry(block, null, null, null, null, isZero ? target : null, start, end);
        }

        if (methodName == "Translate" && mArgs.Count == 2)
            return _wrap(new TranslateBlock { Target = target, Dx = _c.FormatTokens(mArgs[0].S, mArgs[0].E), Dy = _c.FormatTokens(mArgs[1].S, mArgs[1].E) }, start, end);

        if (methodName == "SetPartOffset" && mArgs.Count == 4 && TryGetStringLiteral(mArgs[0], out string? partName))
            return _wrap(new SetPartOffsetBlock { Target = target, PartName = partName!, X = _c.FormatTokens(mArgs[1].S, mArgs[1].E), Y = _c.FormatTokens(mArgs[2].S, mArgs[2].E), Rotation = _c.FormatTokens(mArgs[3].S, mArgs[3].E) }, start, end);

        if (methodName == "SetPartVisible" && mArgs.Count == 2 && TryGetStringLiteral(mArgs[0], out string? visPart))
            return _wrap(new SetPartVisibleBlock { Target = target, PartName = visPart!, VisibleExpr = _c.FormatTokens(mArgs[1].S, mArgs[1].E) }, start, end);

        if (methodName is "SetShaderFloat" or "SetShaderColor" && mArgs.Count >= 2 && TryGetStringLiteral(mArgs[0], out string? uName))
        {
            var vals = new List<string>(mArgs.Count - 1);
            for (int i = 1; i < mArgs.Count; i++) vals.Add(_c.FormatTokens(mArgs[i].S, mArgs[i].E));
            return _wrap(new SetShaderUniformBlock { Target = target, Method = methodName, PartName = null, UniformName = uName!, Values = vals }, start, end);
        }

        if (methodName is "SetPartShaderFloat" or "SetPartShaderColor" && mArgs.Count >= 3 &&
            TryGetStringLiteral(mArgs[0], out string? pName) && TryGetStringLiteral(mArgs[1], out string? puName))
        {
            var vals = new List<string>(mArgs.Count - 2);
            for (int i = 2; i < mArgs.Count; i++) vals.Add(_c.FormatTokens(mArgs[i].S, mArgs[i].E));
            return _wrap(new SetShaderUniformBlock { Target = target, Method = methodName, PartName = pName, UniformName = puName!, Values = vals }, start, end);
        }

        if (methodName == "SpawnAfterimage")
        {
            var args = new List<string>(mArgs.Count);
            foreach (var a in mArgs) args.Add(_c.FormatTokens(a.S, a.E));
            return _wrap(new SpawnAfterimageBlock { Target = target, Args = args }, start, end);
        }

        return null;
    }

    private LuaStatementEntry? ClassifyGlobalCall(int start, int end, string fnName, List<(int S, int E)> gArgs)
    {
        if (fnName == "LerpPart" && gArgs.Count == 9 && TryGetStringLiteral(gArgs[1], out string? lpPart))
        {
            return _wrap(new LerpPartWindowBlock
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

        if (fnName == "ApplyHitForce" && (gArgs.Count == 5 || gArgs.Count == 6))
        {
            return _wrap(new ApplyHitForceBlock
            {
                Attacker = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                Defender = _c.FormatTokens(gArgs[1].S, gArgs[1].E),
                Damage = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                HitStun = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                KnockbackPct = _c.FormatTokens(gArgs[4].S, gArgs[4].E),
                VerticalBoostPct = gArgs.Count == 6 ? _c.FormatTokens(gArgs[5].S, gArgs[5].E) : null
            }, start, end);
        }

        if (fnName == "ApplyLaunchForce" && gArgs.Count == 6)
        {
            return _wrap(new ApplyLaunchForceBlock
            {
                Attacker = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                Defender = _c.FormatTokens(gArgs[1].S, gArgs[1].E),
                Damage = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                HitStun = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                HorizontalPct = _c.FormatTokens(gArgs[4].S, gArgs[4].E),
                VerticalPct = _c.FormatTokens(gArgs[5].S, gArgs[5].E)
            }, start, end);
        }

        if (fnName == "SetHitbox" && gArgs.Count == 5)
        {
            return _wrap(new SetHitboxBlock
            {
                SkillExpr = _c.FormatTokens(gArgs[0].S, gArgs[0].E),
                XOffsetPct = _c.FormatTokens(gArgs[1].S, gArgs[1].E),
                YOffsetPct = _c.FormatTokens(gArgs[2].S, gArgs[2].E),
                WidthPct = _c.FormatTokens(gArgs[3].S, gArgs[3].E),
                HeightPct = _c.FormatTokens(gArgs[4].S, gArgs[4].E)
            }, start, end);
        }

        if (fnName == "SetHitstop" && gArgs.Count == 1)
            return _wrap(new SetHitstopBlock { Frames = _c.FormatTokens(gArgs[0].S, gArgs[0].E) }, start, end);

        if (fnName == "CreateProjectile" && TryParseCreateProjectile(start, end, assignVar: null, isLocal: false, out SpawnProjectileBlock? spb))
            return _wrap(spb!, start, end);

        if (fnName == "SpawnVFX" && gArgs.Count == 2 && TryParseTableKeyValues(gArgs[1].S, gArgs[1].E, out Dictionary<string, (int S, int E)>? vfxFields))
        {
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in vfxFields!) fields[kv.Key] = _c.FormatTokens(kv.Value.S, kv.Value.E);
            return _wrap(new SpawnVFXBlock { Owner = _c.FormatTokens(gArgs[0].S, gArgs[0].E), ConfigFields = fields }, start, end);
        }

        if (fnName == "PlaySkillSfx" && (gArgs.Count == 2 || gArgs.Count == 3))
            return TryBuildSfxEntry(start, end, gArgs);

        if (CameraPostFxFunctions.Contains(fnName))
        {
            var args = new List<string>(gArgs.Count);
            foreach (var a in gArgs) args.Add(_c.FormatTokens(a.S, a.E));
            return _wrap(new CameraOrPostFXBlock { FunctionName = fnName, Args = args }, start, end);
        }

        return null;
    }

    private LuaStatementEntry? TryBuildSfxEntry(int start, int end, List<(int S, int E)> gArgs)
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
        if (gArgs.Count == 3)
        {
            if (!TryParseTableKeyValues(gArgs[2].S, gArgs[2].E, out var ovFields))
                return null;
            foreach (var kv in ovFields!)
                overrides[kv.Key] = _c.FormatTokens(kv.Value.S, kv.Value.E);
        }

        return _wrap(new PlaySkillSfxBlock
        {
            Owner = owner,
            SfxKey = sfxKey,
            IsRawExpression = isRaw,
            Overrides = overrides
        }, start, end);
    }

    public bool TryParseCreateProjectile(int start, int end, string? assignVar, bool isLocal, out SpawnProjectileBlock? block)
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
                    paramNames.Add(_c.Current.Value);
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
                if (_c.Check(LuaTokenKind.Identifier) && _c.Peek(1).Value == "=")
                {
                    string key = _c.Current.Value;
                    _c.Index += 2;
                    fields[key] = _c.ReadExpressionRange();
                    if (_c.Index < e - 1 && (_c.CheckSymbol(",") || _c.CheckSymbol(";")))
                        _c.Index++;
                }
                else
                {
                    return false;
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

        int parenDepth = 0;
        int openIdx = -1;
        for (int i = e - 1; i >= s; i--)
        {
            if (_c.Tokens[i].Kind == LuaTokenKind.Symbol)
            {
                if (_c.Tokens[i].Value == ")") parenDepth++;
                else if (_c.Tokens[i].Value == "(")
                {
                    parenDepth--;
                    if (parenDepth == 0) { openIdx = i; break; }
                }
            }
        }

        if (openIdx - 2 <= s) return false;
        if (_c.Tokens[openIdx - 1].Kind != LuaTokenKind.Identifier ||
            _c.Tokens[openIdx - 2].Kind != LuaTokenKind.Symbol || _c.Tokens[openIdx - 2].Value != ":")
            return false;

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
                args.Add(_c.ReadExpressionRange());
                if (_c.Index < closeParenIdx && !_c.MatchSymbol(","))
                    return false;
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
}
