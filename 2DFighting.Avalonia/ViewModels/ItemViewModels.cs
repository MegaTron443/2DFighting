using System;
using System.Globalization;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.ViewModels;

public sealed record VanillaFighterOption(string DisplayName, string FilePath);

internal static class InvariantNumberHelper
{
    internal static string Format(double value, string format = "G15") =>
        (value == 0.0 ? 0.0 : value).ToString(format, CultureInfo.InvariantCulture);

    internal static bool TryParseDouble(string? raw, out double value)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = 0;
            return false;
        }
        string normalized = raw.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    internal static bool TryParseInt(string? raw, out int value)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = 0;
            return false;
        }
        return int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}

public sealed class ConstantItemViewModel : ObservableObject
{
    private readonly CharacterIr _ir;
    private readonly Action<string> _onMutated;
    private string _key;
    private string _valueText;

    public string Key
    {
        get => _key;
        set
        {
            string next = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(next) || next == _key) return;
            if (_ir.Constants.Remove(_key, out double cur))
            {
                _key = next;
                _ir.Constants[_key] = cur;
                OnPropertyChanged();
                _onMutated($"Rename constant '{next}'");
            }
        }
    }

    public string ValueText
    {
        get => _valueText;
        set
        {
            if (SetProperty(ref _valueText, value ?? "0") &&
                InvariantNumberHelper.TryParseDouble(_valueText, out double d))
            {
                _ir.Constants[_key] = d;
                _onMutated($"Edit constant '{_key}'");
            }
        }
    }

    public ConstantItemViewModel(string key, double value, CharacterIr ir, Action<string> onMutated)
    {
        _key = key;
        _valueText = InvariantNumberHelper.Format(value);
        _ir = ir;
        _onMutated = onMutated;
    }
}

public sealed class SfxItemViewModel : ObservableObject
{
    private readonly Action<string> _onMutated;
    public string Key { get; }
    public SfxDef Model { get; }

    public string Sound
    {
        get => Model.Sound;
        set { if (Model.Sound != value) { Model.Sound = value ?? string.Empty; OnPropertyChanged(); _onMutated($"Edit SFX '{Key}'"); } }
    }

    public string PitchText
    {
        get => InvariantNumberHelper.Format(Model.Pitch);
        set
        {
            if (InvariantNumberHelper.TryParseDouble(value, out double v))
            {
                Model.Pitch = v;
                OnPropertyChanged();
                _onMutated($"Edit SFX '{Key}' pitch");
            }
        }
    }

    public string VolumeText
    {
        get => InvariantNumberHelper.Format(Model.Volume);
        set
        {
            if (InvariantNumberHelper.TryParseDouble(value, out double v))
            {
                Model.Volume = v;
                OnPropertyChanged();
                _onMutated($"Edit SFX '{Key}' volume");
            }
        }
    }

    public SfxItemViewModel(string key, SfxDef model, Action<string> onMutated)
    {
        Key = key;
        Model = model;
        _onMutated = onMutated;
    }
}

public sealed class PartItemViewModel : ObservableObject
{
    private readonly Action<string> _onMutated;
    public string Name { get; }
    public PartIr Model { get; }

    public int ZOrder
    {
        get => Model.ZOrder;
        set { if (Model.ZOrder != value) { Model.ZOrder = value; OnPropertyChanged(); _onMutated($"Edit part '{Name}' ZOrder"); } }
    }

    public bool Visible
    {
        get => Model.Visible;
        set { if (Model.Visible != value) { Model.Visible = value; OnPropertyChanged(); _onMutated($"Toggle part '{Name}' visible"); } }
    }

    public double OffsetXPct
    {
        get => Model.OffsetXPct;
        set { if (Math.Abs(Model.OffsetXPct - value) > 1e-6) { Model.OffsetXPct = value; RefreshNotifications(); _onMutated($"Move part '{Name}'"); } }
    }

    public double OffsetYPct
    {
        get => Model.OffsetYPct;
        set { if (Math.Abs(Model.OffsetYPct - value) > 1e-6) { Model.OffsetYPct = value; RefreshNotifications(); _onMutated($"Move part '{Name}'"); } }
    }

    public double WidthPct
    {
        get => Model.WidthPct;
        set { if (Math.Abs(Model.WidthPct - value) > 1e-6) { Model.WidthPct = Math.Max(0.02, value); RefreshNotifications(); _onMutated($"Resize part '{Name}'"); } }
    }

    public double HeightPct
    {
        get => Model.HeightPct;
        set { if (Math.Abs(Model.HeightPct - value) > 1e-6) { Model.HeightPct = Math.Max(0.02, value); RefreshNotifications(); _onMutated($"Resize part '{Name}'"); } }
    }

    public double RotationDeg
    {
        get => Model.RotationDeg;
        set { if (Math.Abs(Model.RotationDeg - value) > 1e-6) { Model.RotationDeg = value; RefreshNotifications(); _onMutated($"Rotate part '{Name}'"); } }
    }

    public string OffsetXText
    {
        get => InvariantNumberHelper.Format(OffsetXPct, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) OffsetXPct = v; }
    }

    public string OffsetYText
    {
        get => InvariantNumberHelper.Format(OffsetYPct, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) OffsetYPct = v; }
    }

    public string WidthPctText
    {
        get => InvariantNumberHelper.Format(WidthPct, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) WidthPct = v; }
    }

    public string HeightPctText
    {
        get => InvariantNumberHelper.Format(HeightPct, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) HeightPct = v; }
    }

    public string RotationText
    {
        get => InvariantNumberHelper.Format(RotationDeg, "0.##");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) RotationDeg = v; }
    }

    public string SpriteSheet
    {
        get => Model.SpriteSheet ?? "";
        set { Model.SpriteSheet = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); OnPropertyChanged(); _onMutated($"Edit part '{Name}' sprite"); }
    }

    public string Shader
    {
        get => Model.Shader ?? "";
        set { Model.Shader = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); OnPropertyChanged(); _onMutated($"Edit part '{Name}' shader"); }
    }

    public string OffsetSummary => string.Format(CultureInfo.InvariantCulture, "{0} ({1:F3}, {2:F3})", Name, OffsetXPct, OffsetYPct);

    public void RefreshNotifications()
    {
        OnPropertyChanged(nameof(OffsetXPct));
        OnPropertyChanged(nameof(OffsetYPct));
        OnPropertyChanged(nameof(WidthPct));
        OnPropertyChanged(nameof(HeightPct));
        OnPropertyChanged(nameof(RotationDeg));
        OnPropertyChanged(nameof(OffsetXText));
        OnPropertyChanged(nameof(OffsetYText));
        OnPropertyChanged(nameof(WidthPctText));
        OnPropertyChanged(nameof(HeightPctText));
        OnPropertyChanged(nameof(RotationText));
        OnPropertyChanged(nameof(OffsetSummary));
    }

    public PartItemViewModel(string name, PartIr model, Action<string> onMutated)
    {
        Name = name;
        Model = model;
        _onMutated = onMutated;
    }
}

public sealed class SkillItemViewModel : ObservableObject
{
    private readonly Action<string> _onMutated;
    public string Name { get; }
    public SkillIr Model { get; }

    public string InputTrigger
    {
        get => Model.InputTrigger;
        set { if (Model.InputTrigger != value) { Model.InputTrigger = value ?? string.Empty; OnPropertyChanged(); _onMutated($"Edit skill '{Name}' input"); } }
    }

    public string Animation
    {
        get => Model.Animation;
        set { if (Model.Animation != value) { Model.Animation = value ?? string.Empty; OnPropertyChanged(); _onMutated($"Edit skill '{Name}' animation"); } }
    }

    public int Damage
    {
        get => Model.Damage;
        set { if (Model.Damage != value) { Model.Damage = value; OnPropertyChanged(); OnPropertyChanged(nameof(FrameSummary)); _onMutated($"Edit skill '{Name}' damage"); } }
    }

    public string AttackHeight
    {
        get => Model.AttackHeight;
        set { if (Model.AttackHeight != value) { Model.AttackHeight = value; OnPropertyChanged(); _onMutated($"Edit skill '{Name}' height"); } }
    }

    public int StartupFrames
    {
        get => Model.StartupFrames;
        set { if (Model.StartupFrames != value) { Model.StartupFrames = Math.Max(0, value); OnPropertyChanged(); OnPropertyChanged(nameof(FrameSummary)); _onMutated($"Edit skill '{Name}' startup"); } }
    }

    public int ActiveFrames
    {
        get => Model.ActiveFrames;
        set { if (Model.ActiveFrames != value) { Model.ActiveFrames = Math.Max(0, value); OnPropertyChanged(); OnPropertyChanged(nameof(FrameSummary)); _onMutated($"Edit skill '{Name}' active"); } }
    }

    public int RecoveryFrames
    {
        get => Model.RecoveryFrames;
        set { if (Model.RecoveryFrames != value) { Model.RecoveryFrames = Math.Max(0, value); OnPropertyChanged(); OnPropertyChanged(nameof(FrameSummary)); _onMutated($"Edit skill '{Name}' recovery"); } }
    }

    public double HitStun
    {
        get => Model.HitStun;
        set { if (Math.Abs(Model.HitStun - value) > 1e-6) { Model.HitStun = Math.Max(0, value); OnPropertyChanged(); OnPropertyChanged(nameof(HitStunText)); _onMutated($"Edit skill '{Name}' hitstun"); } }
    }

    public double CooldownTime
    {
        get => Model.CooldownTime;
        set { if (Math.Abs(Model.CooldownTime - value) > 1e-6) { Model.CooldownTime = Math.Max(0, value); OnPropertyChanged(); OnPropertyChanged(nameof(CooldownText)); _onMutated($"Edit skill '{Name}' cooldown"); } }
    }

    public string HitStunText
    {
        get => InvariantNumberHelper.Format(HitStun, "0.###");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) HitStun = v; }
    }

    public string CooldownText
    {
        get => InvariantNumberHelper.Format(CooldownTime, "0.###");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) CooldownTime = v; }
    }

    public double HitboxX
    {
        get => Model.Hitbox?.XOffsetPct ?? 0.0;
        set { EnsureHitbox(); Model.Hitbox!.XOffsetPct = value; RefreshHitboxNotifications(); _onMutated($"Edit '{Name}' hitbox"); }
    }

    public double HitboxY
    {
        get => Model.Hitbox?.YOffsetPct ?? 0.0;
        set { EnsureHitbox(); Model.Hitbox!.YOffsetPct = value; RefreshHitboxNotifications(); _onMutated($"Edit '{Name}' hitbox"); }
    }

    public double HitboxW
    {
        get => Model.Hitbox?.WidthPct ?? 0.2;
        set { EnsureHitbox(); Model.Hitbox!.WidthPct = Math.Max(0.02, value); RefreshHitboxNotifications(); _onMutated($"Edit '{Name}' hitbox"); }
    }

    public double HitboxH
    {
        get => Model.Hitbox?.HeightPct ?? 0.2;
        set { EnsureHitbox(); Model.Hitbox!.HeightPct = Math.Max(0.02, value); RefreshHitboxNotifications(); _onMutated($"Edit '{Name}' hitbox"); }
    }

    public string HitboxXText
    {
        get => InvariantNumberHelper.Format(HitboxX, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) HitboxX = v; }
    }

    public string HitboxYText
    {
        get => InvariantNumberHelper.Format(HitboxY, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) HitboxY = v; }
    }

    public string HitboxWText
    {
        get => InvariantNumberHelper.Format(HitboxW, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) HitboxW = v; }
    }

    public string HitboxHText
    {
        get => InvariantNumberHelper.Format(HitboxH, "0.####");
        set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) HitboxH = v; }
    }

    public string FrameSummary => $"{Name} ({StartupFrames}/{ActiveFrames}/{RecoveryFrames}f, {Damage} dmg)";

    public void EnsureHitbox() => Model.Hitbox ??= new HitboxIr();

    public void RefreshHitboxNotifications()
    {
        OnPropertyChanged(nameof(HitboxX));
        OnPropertyChanged(nameof(HitboxY));
        OnPropertyChanged(nameof(HitboxW));
        OnPropertyChanged(nameof(HitboxH));
        OnPropertyChanged(nameof(HitboxXText));
        OnPropertyChanged(nameof(HitboxYText));
        OnPropertyChanged(nameof(HitboxWText));
        OnPropertyChanged(nameof(HitboxHText));
    }

    public SkillItemViewModel(string name, SkillIr model, Action<string> onMutated)
    {
        Name = name;
        Model = model;
        _onMutated = onMutated;
    }
}

public sealed class BlockPaletteItemViewModel : ObservableObject
{
    private bool _isAllowed;
    private string _disabledReason = string.Empty;

    public BlockType BlockType { get; }
    public string DisplayName => BlockType.ToString();
    public string CategoryColor => VisualBlockNodeViewModel.GetCategoryBrush(BlockType);
    public string CategoryGroup => BlockType switch
    {
        BlockType.OnFrameEquals or BlockType.OnFrameRange or BlockType.IfCondition or BlockType.ForLoop => "Flow",
        BlockType.LerpPartWindow or BlockType.SetPartOffset or BlockType.SetPartVisible or BlockType.SetShaderUniform or BlockType.SpawnAfterimage => "Anim",
        BlockType.SetVelocity or BlockType.Translate or BlockType.TeleportClean or BlockType.SetCustomData => "Physics",
        BlockType.RawLuaBlock => "Raw",
        _ => "Combat"
    };

    public bool IsAllowed { get => _isAllowed; set => SetProperty(ref _isAllowed, value); }
    public string DisabledReason { get => _disabledReason; set => SetProperty(ref _disabledReason, value); }

    public BlockPaletteItemViewModel(BlockType type) => BlockType = type;
}

public sealed class HistoryItemViewModel
{
    public int Version { get; }
    public string Description { get; }
    public string TimeLabel { get; }
    public bool IsCheckpoint { get; }
    public bool IsCurrent { get; }
    public string VersionBadge => IsCheckpoint ? $"★ v{Version}" : $"v{Version}";
    public string BadgeColor => IsCurrent ? "#2563EB" : IsCheckpoint ? "#D97706" : "#334155";

    public HistoryItemViewModel(int version, string description, DateTimeOffset timestamp, bool isCheckpoint, bool isCurrent)
    {
        Version = version;
        Description = description;
        TimeLabel = timestamp.LocalDateTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        IsCheckpoint = isCheckpoint;
        IsCurrent = isCurrent;
    }
}
