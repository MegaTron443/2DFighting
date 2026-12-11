using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.ViewModels;

public sealed class BlockFieldItem : ObservableObject
{
    private string _value;
    private readonly Action<string> _setter;
    private readonly Action _onChanged;

    public string Label { get; }
    public string Hint { get; }

    public string Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value ?? string.Empty))
            {
                _setter(_value);
                _onChanged();
            }
        }
    }

    public BlockFieldItem(string label, string initialValue, Action<string> setter, Action onChanged, string hint = "")
    {
        Label = label;
        _value = initialValue ?? string.Empty;
        _setter = setter;
        _onChanged = onChanged;
        Hint = hint;
    }
}

public sealed class VisualBlockNodeViewModel : ObservableObject
{
    private readonly Action _onMutated;
    private bool _isSelected;
    private string _summaryText = string.Empty;

    public ActionBlock Model { get; }
    public VisualBlockNodeViewModel? ParentNode { get; }
    public CallbackContext Context { get; }
    public string? ContainerSlot { get; }
    public int Depth { get; }

    public BlockType BlockType => Model.Type;
    public string BlockId => Model.Id;
    public string HeaderTitle => Model.Type.ToString();
    public string CategoryColor => GetCategoryBrush(Model.Type);

    public bool CanHaveChildren => BlockConnectionRules.CanContainChildren(Model.Type);
    public bool HasPrimaryChildren => CanHaveChildren;
    public bool HasSecondaryChildren => Model is IfConditionBlock or SpawnProjectileBlock;

    public string PrimarySlotLabel => Model switch
    {
        SpawnProjectileBlock => "Trajectory (on tick)",
        IfConditionBlock => "Then",
        ForLoopBlock => "Loop Body",
        _ => "Do"
    };

    public string SecondarySlotLabel => Model switch
    {
        SpawnProjectileBlock => "OnHit (projectile hit)",
        IfConditionBlock => "Else",
        _ => string.Empty
    };

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                OnPropertyChanged(nameof(SelectionBorderColor));
        }
    }

    public string SelectionBorderColor => IsSelected ? "#38BDF8" : "#3B4559";

    public string SummaryText
    {
        get => _summaryText;
        private set => SetProperty(ref _summaryText, value);
    }

    public ObservableCollection<BlockFieldItem> Fields { get; } = new();
    public ObservableCollection<VisualBlockNodeViewModel> Children { get; } = new();
    public ObservableCollection<VisualBlockNodeViewModel> SecondaryChildren { get; } = new();

    public VisualBlockNodeViewModel(
        ActionBlock model,
        CallbackContext context,
        Action onMutated,
        VisualBlockNodeViewModel? parentNode = null,
        string? containerSlot = null,
        int depth = 0)
    {
        Model = model;
        Context = context;
        _onMutated = onMutated;
        ParentNode = parentNode;
        ContainerSlot = containerSlot;
        Depth = depth;

        BuildFields();
        RebuildChildren();
        UpdateSummary();
    }

    private void OnFieldEdited()
    {
        UpdateSummary();
        _onMutated();
    }

    private void BuildFields()
    {
        Fields.Clear();
        switch (Model)
        {
            case OnFrameEqualsBlock eq:
                AddField("Frame", eq.Frame.ToString(CultureInfo.InvariantCulture),
                    v => { if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) eq.Frame = n; }, "Exact action frame");
                AddField("FrameVar", eq.FrameVar, v => eq.FrameVar = v);
                break;

            case OnFrameRangeBlock rng:
                AddField("Start", rng.StartFrame?.ToString(CultureInfo.InvariantCulture) ?? "",
                    v => rng.StartFrame = int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : null, "Inclusive start frame");
                AddField("End", rng.EndFrame?.ToString(CultureInfo.InvariantCulture) ?? "",
                    v => rng.EndFrame = int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : null, "Inclusive end frame");
                AddField("Var", rng.FrameVar, v => rng.FrameVar = v);
                break;

            case IfConditionBlock ifb:
                AddField("Condition", ifb.Condition, v => ifb.Condition = v, "Lua boolean expression");
                break;

            case ForLoopBlock fl:
                AddField("Var", fl.IteratorVar, v => fl.IteratorVar = v);
                AddField("Start", fl.StartExpr, v => fl.StartExpr = v);
                AddField("End", fl.EndExpr, v => fl.EndExpr = v);
                AddField("Step", fl.StepExpr ?? "", v => fl.StepExpr = string.IsNullOrWhiteSpace(v) ? null : v);
                break;

            case LerpPartWindowBlock lp:
                AddField("Part", lp.PartName, v => lp.PartName = v);
                AddField("X0", lp.X0, v => lp.X0 = v);
                AddField("Y0", lp.Y0, v => lp.Y0 = v);
                AddField("R0", lp.R0, v => lp.R0 = v);
                AddField("X1", lp.X1, v => lp.X1 = v);
                AddField("Y1", lp.Y1, v => lp.Y1 = v);
                AddField("R1", lp.R1, v => lp.R1 = v);
                AddField("T", lp.TExpr, v => lp.TExpr = v, "Progress 0..1");
                break;

            case SetPartOffsetBlock spo:
                AddField("Part", spo.PartName, v => spo.PartName = v);
                AddField("X", spo.X, v => spo.X = v);
                AddField("Y", spo.Y, v => spo.Y = v);
                AddField("Rot", spo.Rotation, v => spo.Rotation = v);
                break;

            case SetPartVisibleBlock spv:
                AddField("Part", spv.PartName, v => spv.PartName = v);
                AddField("Visible", spv.VisibleExpr, v => spv.VisibleExpr = v);
                break;

            case SetShaderUniformBlock ssu:
                AddField("Method", ssu.Method, v => ssu.Method = v);
                AddField("Uniform", ssu.UniformName, v => ssu.UniformName = v);
                AddField("Part", ssu.PartName ?? "", v => ssu.PartName = string.IsNullOrWhiteSpace(v) ? null : v);
                AddField("Values", string.Join(", ", ssu.Values), v =>
                {
                    ssu.Values.Clear();
                    foreach (string s in v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                        ssu.Values.Add(s);
                });
                break;

            case SpawnAfterimageBlock sai:
                AddField("Target", sai.Target, v => sai.Target = v);
                AddField("Args (R,G,B)", string.Join(", ", sai.Args), v =>
                {
                    sai.Args.Clear();
                    foreach (string s in v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                        sai.Args.Add(s);
                });
                break;

            case SetVelocityBlock sv:
                AddField("Target", sv.Target, v => sv.Target = v);
                AddField("Vx", sv.Vx, v => sv.Vx = v);
                AddField("Vy", sv.Vy, v => sv.Vy = v);
                break;

            case TranslateBlock tr:
                AddField("Target", tr.Target, v => tr.Target = v);
                AddField("Dx", tr.Dx, v => tr.Dx = v);
                AddField("Dy", tr.Dy, v => tr.Dy = v);
                break;

            case TeleportCleanBlock tc:
                AddField("Target", tc.Target, v => tc.Target = v);
                AddField("X", tc.X, v => tc.X = v);
                AddField("Y", tc.Y, v => tc.Y = v);
                AddField("ZeroVel", tc.ZeroVelocity ? "true" : "false",
                    v => tc.ZeroVelocity = bool.TryParse(v, out bool b) && b, "Emits SavePreviousState()");
                break;

            case SetCustomDataBlock scd:
                AddField("Target", scd.Target, v => scd.Target = v);
                AddField("Key", scd.Key, v => scd.Key = v);
                AddField("Value", scd.ValueExpr, v => scd.ValueExpr = v);
                break;

            case ApplyHitForceBlock ahf:
                AddField("Damage", ahf.Damage, v => ahf.Damage = v);
                AddField("HitStun", ahf.HitStun, v => ahf.HitStun = v);
                AddField("Knockback", ahf.KnockbackPct, v => ahf.KnockbackPct = v);
                AddField("VBoost", ahf.VerticalBoostPct ?? "", v => ahf.VerticalBoostPct = string.IsNullOrWhiteSpace(v) ? null : v);
                break;

            case ApplyLaunchForceBlock alf:
                AddField("Damage", alf.Damage, v => alf.Damage = v);
                AddField("HitStun", alf.HitStun, v => alf.HitStun = v);
                AddField("HorizPct", alf.HorizontalPct, v => alf.HorizontalPct = v);
                AddField("VertPct", alf.VerticalPct, v => alf.VerticalPct = v);
                break;

            case SetHitboxBlock shb:
                AddField("XOff", shb.XOffsetPct, v => shb.XOffsetPct = v);
                AddField("YOff", shb.YOffsetPct, v => shb.YOffsetPct = v);
                AddField("Width", shb.WidthPct, v => shb.WidthPct = v);
                AddField("Height", shb.HeightPct, v => shb.HeightPct = v);
                break;

            case SetHitstopBlock shs:
                AddField("Frames", shs.Frames, v => shs.Frames = v);
                break;

            case SpawnProjectileBlock sp:
                AddField("AssignVar", sp.AssignToVar ?? "", v => { sp.AssignToVar = string.IsNullOrWhiteSpace(v) ? null : v; sp.IsLocalAssign = !string.IsNullOrWhiteSpace(v); });
                AddField("XOff", sp.ConfigFields.GetValueOrDefault("x_offset_pct", "0.06"), v => sp.ConfigFields["x_offset_pct"] = v);
                AddField("YOff", sp.ConfigFields.GetValueOrDefault("y_offset_pct", "-0.02"), v => sp.ConfigFields["y_offset_pct"] = v);
                AddField("SpeedX", sp.ConfigFields.GetValueOrDefault("speed_x_pct", "0.7"), v => sp.ConfigFields["speed_x_pct"] = v);
                AddField("Damage", sp.ConfigFields.GetValueOrDefault("damage", "8"), v => sp.ConfigFields["damage"] = v);
                AddField("Lifetime", sp.ConfigFields.GetValueOrDefault("lifetime", "0.75"), v => sp.ConfigFields["lifetime"] = v);
                AddField("Shader", sp.ConfigFields.GetValueOrDefault("shader", ""), v =>
                {
                    if (string.IsNullOrWhiteSpace(v)) sp.ConfigFields.Remove("shader");
                    else sp.ConfigFields["shader"] = v;
                });
                break;

            case SpawnVFXBlock vfx:
                AddField("Preset", vfx.ConfigFields.GetValueOrDefault("preset", "\"Shockwave\""), v => vfx.ConfigFields["preset"] = v);
                AddField("Scale", vfx.ConfigFields.GetValueOrDefault("scale", "1.0"), v => vfx.ConfigFields["scale"] = v);
                AddField("XOff", vfx.ConfigFields.GetValueOrDefault("x_offset_pct", "0"), v =>
                {
                    if (string.IsNullOrWhiteSpace(v)) vfx.ConfigFields.Remove("x_offset_pct");
                    else vfx.ConfigFields["x_offset_pct"] = v;
                });
                AddField("YOff", vfx.ConfigFields.GetValueOrDefault("y_offset_pct", "0"), v =>
                {
                    if (string.IsNullOrWhiteSpace(v)) vfx.ConfigFields.Remove("y_offset_pct");
                    else vfx.ConfigFields["y_offset_pct"] = v;
                });
                break;

            case PlaySkillSfxBlock sfx:
                AddField("SfxKey", sfx.SfxKey, v => sfx.SfxKey = v);
                AddField("RawExpr", sfx.IsRawExpression ? "true" : "false", v => sfx.IsRawExpression = bool.TryParse(v, out bool b) && b);
                break;

            case CameraOrPostFXBlock cam:
                AddField("Function", cam.FunctionName, v => cam.FunctionName = v);
                AddField("Args", string.Join(", ", cam.Args), v =>
                {
                    cam.Args.Clear();
                    foreach (string s in v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                        cam.Args.Add(s);
                });
                break;

            case RawLuaBlock raw:
                AddField("Lua", raw.Source, v => raw.Source = v);
                break;
        }
    }

    private void AddField(string label, string value, Action<string> setter, string hint = "")
    {
        Fields.Add(new BlockFieldItem(label, value, setter, OnFieldEdited, hint));
    }

    public void RebuildChildren()
    {
        Children.Clear();
        SecondaryChildren.Clear();

        CallbackContext childCtx = BlockConnectionRules.ResolveChildContext(Context, Model.Type, "Body");
        switch (Model)
        {
            case OnFrameEqualsBlock eq:
                foreach (ActionBlock b in eq.Body)
                    Children.Add(new VisualBlockNodeViewModel(b, childCtx, _onMutated, this, "Body", Depth + 1));
                break;
            case OnFrameRangeBlock rng:
                foreach (ActionBlock b in rng.Body)
                    Children.Add(new VisualBlockNodeViewModel(b, childCtx, _onMutated, this, "Body", Depth + 1));
                break;
            case IfConditionBlock ifb:
                foreach (ActionBlock b in ifb.ThenBody)
                    Children.Add(new VisualBlockNodeViewModel(b, childCtx, _onMutated, this, "Then", Depth + 1));
                foreach (ActionBlock b in ifb.ElseBody)
                    SecondaryChildren.Add(new VisualBlockNodeViewModel(b, childCtx, _onMutated, this, "Else", Depth + 1));
                break;
            case ForLoopBlock fl:
                foreach (ActionBlock b in fl.Body)
                    Children.Add(new VisualBlockNodeViewModel(b, childCtx, _onMutated, this, "Body", Depth + 1));
                break;
            case SpawnProjectileBlock sp:
                CallbackContext trajCtx = BlockConnectionRules.ResolveChildContext(Context, BlockType.SpawnProjectile, "Trajectory");
                CallbackContext hitCtx = BlockConnectionRules.ResolveChildContext(Context, BlockType.SpawnProjectile, "OnHit");
                foreach (ActionBlock b in sp.Trajectory)
                    Children.Add(new VisualBlockNodeViewModel(b, trajCtx, _onMutated, this, "Trajectory", Depth + 1));
                foreach (ActionBlock b in sp.OnHit)
                    SecondaryChildren.Add(new VisualBlockNodeViewModel(b, hitCtx, _onMutated, this, "OnHit", Depth + 1));
                break;
        }
    }

    public bool TryAddChild(BlockType childType, bool secondarySlot, CharacterIr? ir, out ActionBlock? created, out string error)
    {
        created = null;
        string slot = Model switch
        {
            SpawnProjectileBlock => secondarySlot ? "OnHit" : "Trajectory",
            IfConditionBlock => secondarySlot ? "Else" : "Then",
            _ => "Body"
        };

        ConnectionCheckResult check = BlockConnectionRules.CanConnect(Context, Model.Type, childType, slot, Depth + 1);
        if (!check.Allowed)
        {
            error = check.Reason;
            return false;
        }

        CallbackContext effectiveCtx = BlockConnectionRules.ResolveChildContext(Context, Model.Type, slot);
        created = BlockConnectionRules.CreateDefaultBlock(childType, effectiveCtx, ir);

        List<ActionBlock>? targetList = GetBackingList(secondarySlot);
        if (targetList == null)
        {
            error = $"Block {Model.Type} has no target slot '{slot}'.";
            created = null;
            return false;
        }

        targetList.Add(created);
        RebuildChildren();
        UpdateSummary();
        _onMutated();
        error = string.Empty;
        return true;
    }

    public bool RemoveChild(VisualBlockNodeViewModel child)
    {
        List<ActionBlock>? list = GetBackingList(SecondaryChildren.Contains(child));
        if (list == null) return false;
        if (!list.Remove(child.Model)) return false;

        RebuildChildren();
        UpdateSummary();
        _onMutated();
        return true;
    }

    public bool MoveChild(VisualBlockNodeViewModel child, int delta)
    {
        List<ActionBlock>? list = GetBackingList(SecondaryChildren.Contains(child));
        if (list == null) return false;
        int idx = list.IndexOf(child.Model);
        int newIdx = idx + delta;
        if (idx < 0 || newIdx < 0 || newIdx >= list.Count) return false;

        ActionBlock item = list[idx];
        list.RemoveAt(idx);
        list.Insert(newIdx, item);

        RebuildChildren();
        UpdateSummary();
        _onMutated();
        return true;
    }

    public List<ActionBlock>? GetBackingList(bool secondarySlot) => Model switch
    {
        OnFrameEqualsBlock eq when !secondarySlot => eq.Body,
        OnFrameRangeBlock rng when !secondarySlot => rng.Body,
        IfConditionBlock ifb => secondarySlot ? ifb.ElseBody : ifb.ThenBody,
        ForLoopBlock fl when !secondarySlot => fl.Body,
        SpawnProjectileBlock sp => secondarySlot ? sp.OnHit : sp.Trajectory,
        _ => null
    };

    private void UpdateSummary()
    {
        SummaryText = Model switch
        {
            OnFrameEqualsBlock eq => $"when {eq.FrameVar} == {eq.Frame} ({eq.Body.Count} blocks)",
            OnFrameRangeBlock rng => $"when {rng.FrameVar} in [{rng.StartFrame?.ToString() ?? "*"}..{rng.EndFrame?.ToString() ?? "*"}]",
            IfConditionBlock ifb => $"if {ifb.Condition}",
            ForLoopBlock fl => $"for {fl.IteratorVar} = {fl.StartExpr} .. {fl.EndExpr}",
            LerpPartWindowBlock lp => $"Lerp '{lp.PartName}' -> ({lp.X1}, {lp.Y1}, {lp.R1}deg)",
            SetPartOffsetBlock spo => $"Part '{spo.PartName}' @ ({spo.X}, {spo.Y}, {spo.Rotation}deg)",
            SetPartVisibleBlock spv => $"Part '{spv.PartName}' visible = {spv.VisibleExpr}",
            SetShaderUniformBlock ssu => $"{ssu.Method}('{ssu.UniformName}')",
            SpawnAfterimageBlock sai => $"{sai.Target}:SpawnAfterimage(...)",
            SetVelocityBlock sv => $"{sv.Target} vel = ({sv.Vx}, {sv.Vy})",
            TranslateBlock tr => $"{tr.Target} += ({tr.Dx}, {tr.Dy})",
            TeleportCleanBlock tc => $"TeleportClean({tc.X}, {tc.Y}) + SavePreviousState()",
            SetCustomDataBlock scd => $"CustomData['{scd.Key}'] = {scd.ValueExpr}",
            ApplyHitForceBlock ahf => $"Hit dmg={ahf.Damage}, stun={ahf.HitStun}, kb={ahf.KnockbackPct}",
            ApplyLaunchForceBlock alf => $"Launch dmg={alf.Damage}, ({alf.HorizontalPct}, {alf.VerticalPct})",
            SetHitboxBlock shb => $"SetHitbox({shb.XOffsetPct}, {shb.YOffsetPct}, {shb.WidthPct}, {shb.HeightPct})",
            SetHitstopBlock shs => $"Hitstop {shs.Frames} frames",
            SpawnProjectileBlock sp => $"Projectile dmg={sp.ConfigFields.GetValueOrDefault("damage", "?")} (traj={sp.Trajectory.Count}, hit={sp.OnHit.Count})",
            SpawnVFXBlock vfx => $"VFX {vfx.ConfigFields.GetValueOrDefault("preset", "?")}",
            PlaySkillSfxBlock sfx => $"SFX {sfx.SfxKey}",
            CameraOrPostFXBlock cam => $"{cam.FunctionName}({string.Join(", ", cam.Args)})",
            RawLuaBlock raw => $"Raw Lua ({raw.StartLine}..{raw.EndLine})",
            _ => Model.Type.ToString()
        };
    }

    public static string GetCategoryBrush(BlockType t) => t switch
    {
        BlockType.OnFrameEquals or BlockType.OnFrameRange or BlockType.IfCondition or BlockType.ForLoop => "#B45309",
        BlockType.LerpPartWindow or BlockType.SetPartOffset or BlockType.SetPartVisible or BlockType.SetShaderUniform or BlockType.SpawnAfterimage => "#1D4ED8",
        BlockType.SetVelocity or BlockType.Translate or BlockType.TeleportClean or BlockType.SetCustomData => "#047857",
        BlockType.RawLuaBlock => "#4B5563",
        _ => "#B91C1C"
    };
}
