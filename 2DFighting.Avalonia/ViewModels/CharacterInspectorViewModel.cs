using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.ViewModels;

/// <summary>
/// Manages character profile metadata, physics constants, body parts, skills, and audio bank items.
/// </summary>
public sealed class CharacterInspectorViewModel : ObservableObject
{
    private readonly Func<CharacterIr> _getIr;
    private readonly Action<string> _onMutated;
    private readonly Action _onVariablesChanged;

    private PartItemViewModel? _selectedPart;
    private SkillItemViewModel? _selectedSkill;

    public ObservableCollection<ConstantItemViewModel> Constants { get; } = new();
    public ObservableCollection<SfxItemViewModel> SfxEntries { get; } = new();
    public ObservableCollection<PartItemViewModel> Parts { get; } = new();
    public ObservableCollection<SkillItemViewModel> Skills { get; } = new();
    public ObservableCollection<string> AvailablePartNames { get; } = new();
    public ObservableCollection<string> AvailableSfxKeys { get; } = new();

    public IReadOnlyList<string> AttackHeights { get; } = new[] { "mid", "low", "overhead" };

    public string CharacterName
    {
        get => _getIr().Name;
        set
        {
            CharacterIr ir = _getIr();
            if (ir.Name != value)
            {
                ir.Name = value ?? "Fighter";
                OnPropertyChanged();
                _onMutated("Rename Character");
            }
        }
    }

    public string CharacterDescription
    {
        get => _getIr().Description;
        set
        {
            CharacterIr ir = _getIr();
            if (ir.Description != value)
            {
                ir.Description = value ?? string.Empty;
                OnPropertyChanged();
                _onMutated("Edit Description");
            }
        }
    }

    public double PhysicsWidthPct
    {
        get => _getIr().Physics.WidthPct;
        set { _getIr().Physics.WidthPct = Math.Max(0.02, value); OnPropertyChanged(); OnPropertyChanged(nameof(PhysicsWidthText)); _onMutated("Edit Physics Width"); }
    }

    public double PhysicsHeightPct
    {
        get => _getIr().Physics.HeightPct;
        set { _getIr().Physics.HeightPct = Math.Max(0.02, value); OnPropertyChanged(); OnPropertyChanged(nameof(PhysicsHeightText)); _onMutated("Edit Physics Height"); }
    }

    public double WalkSpeedPct
    {
        get => _getIr().Physics.WalkSpeedPct;
        set { _getIr().Physics.WalkSpeedPct = value; OnPropertyChanged(); OnPropertyChanged(nameof(WalkSpeedText)); _onMutated("Edit Walk Speed"); }
    }

    public double JumpForcePct
    {
        get => _getIr().Physics.JumpForcePct;
        set { _getIr().Physics.JumpForcePct = value; OnPropertyChanged(); OnPropertyChanged(nameof(JumpForceText)); _onMutated("Edit Jump Force"); }
    }

    public double GravityPct
    {
        get => _getIr().Physics.GravityPct;
        set { _getIr().Physics.GravityPct = value; OnPropertyChanged(); OnPropertyChanged(nameof(GravityText)); _onMutated("Edit Gravity"); }
    }

    public double Friction
    {
        get => _getIr().Physics.Friction;
        set { _getIr().Physics.Friction = value; OnPropertyChanged(); OnPropertyChanged(nameof(FrictionText)); _onMutated("Edit Friction"); }
    }

    public string PhysicsWidthText { get => InvariantNumberHelper.Format(PhysicsWidthPct, "0.####"); set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) PhysicsWidthPct = v; } }
    public string PhysicsHeightText { get => InvariantNumberHelper.Format(PhysicsHeightPct, "0.####"); set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) PhysicsHeightPct = v; } }
    public string WalkSpeedText { get => InvariantNumberHelper.Format(WalkSpeedPct, "0.####"); set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) WalkSpeedPct = v; } }
    public string JumpForceText { get => InvariantNumberHelper.Format(JumpForcePct, "0.####"); set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) JumpForcePct = v; } }
    public string GravityText { get => InvariantNumberHelper.Format(GravityPct, "0.####"); set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) GravityPct = v; } }
    public string FrictionText { get => InvariantNumberHelper.Format(Friction, "0.####"); set { if (InvariantNumberHelper.TryParseDouble(value, out double v)) Friction = v; } }

    public PartItemViewModel? SelectedPart
    {
        get => _selectedPart;
        set { if (SetProperty(ref _selectedPart, value)) OnPropertyChanged(nameof(SelectedPartName)); }
    }

    public string? SelectedPartName => SelectedPart?.Name;

    public SkillItemViewModel? SelectedSkill
    {
        get => _selectedSkill;
        set => SetProperty(ref _selectedSkill, value);
    }

    public RelayCommand AddConstantCommand { get; }
    public RelayCommand AddSfxCommand { get; }
    public RelayCommand AddPartCommand { get; }
    public RelayCommand AddSkillCommand { get; }
    public RelayCommand DeleteSkillCommand { get; }

    public CharacterInspectorViewModel(Func<CharacterIr> getIr, Action<string> onMutated, Action onVariablesChanged)
    {
        _getIr = getIr;
        _onMutated = onMutated;
        _onVariablesChanged = onVariablesChanged;

        AddConstantCommand = new RelayCommand(AddNewConstant);
        AddSfxCommand = new RelayCommand(AddNewSfx);
        AddPartCommand = new RelayCommand(AddNewPart);
        AddSkillCommand = new RelayCommand(AddNewSkill);
        DeleteSkillCommand = new RelayCommand(DeleteSelectedSkill);
    }

    public void NotifyPhysicsChanged()
    {
        OnPropertyChanged(nameof(CharacterName));
        OnPropertyChanged(nameof(CharacterDescription));
        OnPropertyChanged(nameof(PhysicsWidthPct));
        OnPropertyChanged(nameof(PhysicsHeightPct));
        OnPropertyChanged(nameof(WalkSpeedPct));
        OnPropertyChanged(nameof(JumpForcePct));
        OnPropertyChanged(nameof(GravityPct));
        OnPropertyChanged(nameof(Friction));
        OnPropertyChanged(nameof(PhysicsWidthText));
        OnPropertyChanged(nameof(PhysicsHeightText));
        OnPropertyChanged(nameof(WalkSpeedText));
        OnPropertyChanged(nameof(JumpForceText));
        OnPropertyChanged(nameof(GravityText));
        OnPropertyChanged(nameof(FrictionText));
    }

    public void RebuildCollections(string? preferredPart = null, string? preferredSkill = null)
    {
        CharacterIr ir = _getIr();

        Constants.Clear();
        foreach (string k in ir.Constants.Keys.OrderBy(k => k, StringComparer.Ordinal))
            Constants.Add(new ConstantItemViewModel(k, ir.Constants[k], ir, _onMutated));

        SfxEntries.Clear();
        AvailableSfxKeys.Clear();
        foreach (string k in ir.SfxBank.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            SfxEntries.Add(new SfxItemViewModel(k, ir.SfxBank[k], _onMutated));
            AvailableSfxKeys.Add(k);
        }

        Parts.Clear();
        AvailablePartNames.Clear();
        foreach (string k in ir.Rendering.Parts.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            Parts.Add(new PartItemViewModel(k, ir.Rendering.Parts[k], _onMutated));
            AvailablePartNames.Add(k);
        }

        Skills.Clear();
        foreach (string k in ir.Skills.Keys.OrderBy(k => k, StringComparer.Ordinal))
            Skills.Add(new SkillItemViewModel(k, ir.Skills[k], _onMutated));

        _onVariablesChanged();
        SelectedPart = Parts.FirstOrDefault(p => p.Name == preferredPart) ?? Parts.FirstOrDefault();
        SelectedSkill = Skills.FirstOrDefault(s => s.Name == preferredSkill) ?? Skills.FirstOrDefault();
    }

    public void NotifyHurtboxFieldsChanged()
    {
        OnPropertyChanged(nameof(PhysicsWidthPct));
        OnPropertyChanged(nameof(PhysicsHeightPct));
        OnPropertyChanged(nameof(PhysicsWidthText));
        OnPropertyChanged(nameof(PhysicsHeightText));
    }

    public void ApplyHitboxGizmo(double xOff, double yOff, double widthPct, double heightPct)
    {
        if (SelectedSkill == null) return;
        SelectedSkill.EnsureHitbox();
        SelectedSkill.Model.Hitbox!.XOffsetPct = Math.Round(xOff, 4);
        SelectedSkill.Model.Hitbox!.YOffsetPct = Math.Round(yOff, 4);
        SelectedSkill.Model.Hitbox!.WidthPct = Math.Round(Math.Clamp(widthPct, 0.05, 8.0), 4);
        SelectedSkill.Model.Hitbox!.HeightPct = Math.Round(Math.Clamp(heightPct, 0.05, 8.0), 4);
        SelectedSkill.RefreshHitboxNotifications();
        _onMutated($"Resize/Move '{SelectedSkill.Name}' hitbox");
    }

    public void ApplyPartOffsetGizmo(double offsetX, double offsetY)
    {
        if (SelectedPart == null) return;
        SelectedPart.Model.OffsetXPct = Math.Round(offsetX, 4);
        SelectedPart.Model.OffsetYPct = Math.Round(offsetY, 4);
        SelectedPart.RefreshNotifications();
        _onMutated($"Move part '{SelectedPart.Name}'");
    }

    public void ApplyHurtboxGizmo(double widthPct, double heightPct)
    {
        CharacterIr ir = _getIr();
        ir.Physics.WidthPct = Math.Round(Math.Clamp(widthPct, 0.02, 0.50), 4);
        ir.Physics.HeightPct = Math.Round(Math.Clamp(heightPct, 0.02, 0.50), 4);
        NotifyHurtboxFieldsChanged();
        _onMutated("Resize hurtbox");
    }

    private void AddNewConstant()
    {
        CharacterIr ir = _getIr();
        string key = "NEW_CONST";
        int i = 1;
        while (ir.Constants.ContainsKey(key)) key = $"NEW_CONST_{i++}";
        ir.Constants[key] = 1.0;
        RebuildCollections(SelectedPart?.Name, SelectedSkill?.Name);
        _onMutated($"Add constant '{key}'");
    }

    private void AddNewSfx()
    {
        CharacterIr ir = _getIr();
        string key = "sfx_" + (ir.SfxBank.Count + 1);
        while (ir.SfxBank.ContainsKey(key)) key += "_";
        ir.SfxBank[key] = new SfxDef { Sound = "blade_thrust", Pitch = 1.0, Volume = 0.85 };
        RebuildCollections(SelectedPart?.Name, SelectedSkill?.Name);
        _onMutated($"Add SFX '{key}'");
    }

    private void AddNewPart()
    {
        CharacterIr ir = _getIr();
        string key = "part_" + (ir.Rendering.Parts.Count + 1);
        while (ir.Rendering.Parts.ContainsKey(key)) key += "_";
        ir.Rendering.Parts[key] = new PartIr { Name = key, ZOrder = ir.Rendering.Parts.Count + 1, WidthPct = 0.4, HeightPct = 0.4 };
        RebuildCollections(key, SelectedSkill?.Name);
        _onMutated($"Add part '{key}'");
    }

    private void AddNewSkill()
    {
        CharacterIr ir = _getIr();
        string key = "new_skill_" + (ir.Skills.Count + 1);
        while (ir.Skills.ContainsKey(key)) key += "_";
        ir.Skills[key] = new SkillIr
        {
            Name = key,
            InputTrigger = "Keys.KeyTop",
            Animation = ir.Animations.Keys.FirstOrDefault() ?? "idle",
            Damage = 10,
            StartupFrames = 5,
            ActiveFrames = 4,
            RecoveryFrames = 7,
            Hitbox = new HitboxIr { XOffsetPct = 0.65, YOffsetPct = 0.15, WidthPct = 1.10, HeightPct = 0.40 },
            IsCustomLogic = true
        };
        RebuildCollections(SelectedPart?.Name, key);
        _onMutated($"Add skill '{key}'");
    }

    private void DeleteSelectedSkill()
    {
        if (SelectedSkill == null) return;
        string removed = SelectedSkill.Name;
        _getIr().Skills.Remove(removed);
        RebuildCollections(SelectedPart?.Name, null);
        _onMutated($"Delete skill '{removed}'");
    }
}
