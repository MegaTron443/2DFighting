using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using TwoDFighting.Avalonia.Services;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.ViewModels;

/// <summary>
/// Root studio ViewModel coordinating <see cref="ModWorkspaceService"/>, <see cref="DocumentHistoryService"/>,
/// <see cref="CharacterInspectorViewModel"/>, <see cref="VisualCodingViewModel"/>, and <see cref="PreviewTimelineViewModel"/>.
/// </summary>
public sealed class CharacterEditorViewModel : ObservableObject
{
    private readonly CharacterIrTranslator _translator = new();

    private string _modName = "MyMod";
    private string _fighterId = "newfighter";
    private bool _autoSaveEnabled = true;
    private bool _suppressAutoSave;
    private bool _suppressHistory;
    private string _statusMessage = "Ready";
    private string _validationError = string.Empty;
    private string _lastSavedDirectory = string.Empty;
    private string _lastSaveLuaPath = string.Empty;
    private string _lastSaveAxmlPath = string.Empty;

    private string _luaPreviewText = string.Empty;
    private string _axmlPreviewText = string.Empty;
    private string? _selectedVanillaFile;
    private VanillaFighterOption? _selectedVanillaOption;

    public ModWorkspaceService Workspace { get; }
    public DocumentHistoryService History { get; }
    public HistoryTimelineViewModel HistoryTimeline { get; }
    public CharacterInspectorViewModel Inspector { get; }
    public VisualCodingViewModel VisualCoding { get; }
    public PreviewTimelineViewModel Preview { get; }
    public CharacterIr Ir { get; private set; }

    public ObservableCollection<string> VanillaFighterFiles { get; } = new();
    public ObservableCollection<VanillaFighterOption> VanillaOptions { get; } = new();
    public ObservableCollection<HistoryItemViewModel> HistoryItems => HistoryTimeline.Items;

    public ObservableCollection<ConstantItemViewModel> Constants => Inspector.Constants;
    public ObservableCollection<SfxItemViewModel> SfxEntries => Inspector.SfxEntries;
    public ObservableCollection<PartItemViewModel> Parts => Inspector.Parts;
    public ObservableCollection<SkillItemViewModel> Skills => Inspector.Skills;
    public ObservableCollection<string> AvailablePartNames => Inspector.AvailablePartNames;
    public ObservableCollection<string> AvailableSfxKeys => Inspector.AvailableSfxKeys;
    public IReadOnlyList<string> AttackHeights => Inspector.AttackHeights;

    public ObservableCollection<VisualBlockNodeViewModel> RootBlocks => VisualCoding.RootBlocks;
    public ObservableCollection<BlockPaletteItemViewModel> PaletteItems => VisualCoding.PaletteItems;
    public ObservableCollection<string> AvailableVariables => VisualCoding.AvailableVariables;
    public IReadOnlyList<CallbackContext> CallbackOptions => VisualCoding.CallbackOptions;
    public IReadOnlyList<GizmoMode> GizmoModes => Preview.GizmoModes;

    public string ModName
    {
        get => _modName;
        set
        {
            if (SetProperty(ref _modName, value ?? "MyMod"))
            {
                RecordSnapshot("Change Mod Name");
                TriggerAutoSaveIfEnabled();
            }
        }
    }

    public string FighterId
    {
        get => _fighterId;
        set
        {
            if (SetProperty(ref _fighterId, value ?? "custom_fighter"))
            {
                RecordSnapshot("Change Fighter ID");
                TriggerAutoSaveIfEnabled();
            }
        }
    }

    public bool AutoSaveEnabled
    {
        get => _autoSaveEnabled;
        set => SetProperty(ref _autoSaveEnabled, value);
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string ValidationError { get => _validationError; private set => SetProperty(ref _validationError, value); }
    public string LastSavedDirectory { get => _lastSavedDirectory; private set => SetProperty(ref _lastSavedDirectory, value); }
    public string LastSaveLuaPath { get => _lastSaveLuaPath; private set => SetProperty(ref _lastSaveLuaPath, value); }
    public string LastSaveAxmlPath { get => _lastSaveAxmlPath; private set => SetProperty(ref _lastSaveAxmlPath, value); }

    public bool CanUndo => HistoryTimeline.CanUndo;
    public bool CanRedo => HistoryTimeline.CanRedo;
    public string UndoTooltip => HistoryTimeline.UndoTooltip;
    public string RedoTooltip => HistoryTimeline.RedoTooltip;
    public string CheckpointNameInput { get => HistoryTimeline.CheckpointNameInput; set => HistoryTimeline.CheckpointNameInput = value; }

    public string CharacterName { get => Inspector.CharacterName; set => Inspector.CharacterName = value; }
    public string CharacterDescription { get => Inspector.CharacterDescription; set => Inspector.CharacterDescription = value; }
    public double PhysicsWidthPct { get => Inspector.PhysicsWidthPct; set => Inspector.PhysicsWidthPct = value; }
    public double PhysicsHeightPct { get => Inspector.PhysicsHeightPct; set => Inspector.PhysicsHeightPct = value; }
    public double WalkSpeedPct { get => Inspector.WalkSpeedPct; set => Inspector.WalkSpeedPct = value; }
    public double JumpForcePct { get => Inspector.JumpForcePct; set => Inspector.JumpForcePct = value; }
    public double GravityPct { get => Inspector.GravityPct; set => Inspector.GravityPct = value; }
    public double Friction { get => Inspector.Friction; set => Inspector.Friction = value; }
    public string PhysicsWidthText { get => Inspector.PhysicsWidthText; set => Inspector.PhysicsWidthText = value; }
    public string PhysicsHeightText { get => Inspector.PhysicsHeightText; set => Inspector.PhysicsHeightText = value; }
    public string WalkSpeedText { get => Inspector.WalkSpeedText; set => Inspector.WalkSpeedText = value; }
    public string JumpForceText { get => Inspector.JumpForceText; set => Inspector.JumpForceText = value; }
    public string GravityText { get => Inspector.GravityText; set => Inspector.GravityText = value; }
    public string FrictionText { get => Inspector.FrictionText; set => Inspector.FrictionText = value; }

    public PartItemViewModel? SelectedPart { get => Inspector.SelectedPart; set => Inspector.SelectedPart = value; }
    public string? SelectedPartName => Inspector.SelectedPartName;
    public SkillItemViewModel? SelectedSkill { get => Inspector.SelectedSkill; set => Inspector.SelectedSkill = value; }

    public CallbackContext SelectedCallback { get => VisualCoding.SelectedCallback; set => VisualCoding.SelectedCallback = value; }
    public VisualBlockNodeViewModel? SelectedBlock { get => VisualCoding.SelectedBlock; set => VisualCoding.SelectedBlock = value; }
    public BlockFieldItem? ActiveField { get => VisualCoding.ActiveField; set => VisualCoding.ActiveField = value; }
    public bool InsertIntoSecondarySlot { get => VisualCoding.InsertIntoSecondarySlot; set => VisualCoding.InsertIntoSecondarySlot = value; }

    public int CurrentFrame { get => Preview.CurrentFrame; set => Preview.CurrentFrame = value; }
    public int TotalFrames => Preview.TotalFrames;
    public bool IsPlaying { get => Preview.IsPlaying; set => Preview.IsPlaying = value; }
    public bool FacingRight { get => Preview.FacingRight; set => Preview.FacingRight = value; }
    public GizmoMode ActiveGizmoMode { get => Preview.ActiveGizmoMode; set => Preview.ActiveGizmoMode = value; }
    public PreviewFrameState PreviewState => Preview.PreviewState;

    public string LuaPreviewText { get => _luaPreviewText; set => SetProperty(ref _luaPreviewText, value); }
    public string AxmlPreviewText { get => _axmlPreviewText; set => SetProperty(ref _axmlPreviewText, value); }

    public string? SelectedVanillaFile
    {
        get => _selectedVanillaFile;
        set => SetProperty(ref _selectedVanillaFile, value);
    }

    public VanillaFighterOption? SelectedVanillaOption
    {
        get => _selectedVanillaOption;
        set
        {
            if (SetProperty(ref _selectedVanillaOption, value) && value != null)
                _selectedVanillaFile = value.FilePath;
        }
    }

    public RelayCommand SaveNowCommand { get; }
    public RelayCommand ExportZipCommand { get; }
    public RelayCommand NewStarterCommand { get; }
    public RelayCommand LoadSelectedVanillaCommand { get; }
    public RelayCommand ApplyLuaTextCommand { get; }
    public RelayCommand ApplyAxmlTextCommand { get; }

    public RelayCommand UndoCommand => HistoryTimeline.UndoCommand;
    public RelayCommand RedoCommand => HistoryTimeline.RedoCommand;
    public RelayCommand CreateCheckpointCommand => HistoryTimeline.CreateCheckpointCommand;
    public RelayCommand<int> RestoreVersionCommand => HistoryTimeline.RestoreVersionCommand;
    public RelayCommand AddConstantCommand => Inspector.AddConstantCommand;
    public RelayCommand AddSfxCommand => Inspector.AddSfxCommand;
    public RelayCommand AddPartCommand => Inspector.AddPartCommand;
    public RelayCommand AddSkillCommand => Inspector.AddSkillCommand;
    public RelayCommand DeleteSkillCommand => Inspector.DeleteSkillCommand;
    public RelayCommand TogglePlayCommand => Preview.TogglePlayCommand;
    public RelayCommand StepBackCommand => Preview.StepBackCommand;
    public RelayCommand StepForwardCommand => Preview.StepForwardCommand;
    public RelayCommand FlipFacingCommand => Preview.FlipFacingCommand;
    public RelayCommand ClearSelectedBlockCommand => VisualCoding.ClearSelectedBlockCommand;
    public RelayCommand DeleteSelectedBlockCommand => VisualCoding.DeleteSelectedBlockCommand;
    public RelayCommand MoveSelectedBlockUpCommand => VisualCoding.MoveSelectedBlockUpCommand;
    public RelayCommand MoveSelectedBlockDownCommand => VisualCoding.MoveSelectedBlockDownCommand;
    public RelayCommand<BlockType> AddBlockCommand => VisualCoding.AddBlockCommand;
    public RelayCommand<string> InsertVariableCommand => VisualCoding.InsertVariableCommand;

    public CharacterEditorViewModel(ModWorkspaceService? workspace = null, bool enablePlaybackTimer = true)
    {
        Workspace = workspace ?? new ModWorkspaceService();
        History = new DocumentHistoryService();
        HistoryTimeline = new HistoryTimelineViewModel(History, Undo, Redo, CreateCheckpoint, RestoreVersion);
        Ir = ModWorkspaceService.CreateStarterCharacter();

        VisualCoding = new VisualCodingViewModel(
            () => Ir,
            () => Inspector?.SelectedSkill,
            reason => NotifyIrMutated(reason),
            err => ValidationError = err);

        Inspector = new CharacterInspectorViewModel(
            () => Ir,
            reason => NotifyIrMutated(reason),
            () => VisualCoding.RefreshVariableList());

        Preview = new PreviewTimelineViewModel(
            () => Ir,
            () => Inspector.SelectedSkill?.Model,
            enablePlaybackTimer);

        WireChildNotifications();

        foreach (string f in Workspace.ListVanillaFighterFiles())
        {
            VanillaFighterFiles.Add(f);
            string label = Path.GetFileNameWithoutExtension(f);
            if (!string.IsNullOrEmpty(label))
                label = char.ToUpperInvariant(label[0]) + label[1..];
            VanillaOptions.Add(new VanillaFighterOption(label, f));
        }
        _selectedVanillaOption = VanillaOptions.FirstOrDefault();
        _selectedVanillaFile = _selectedVanillaOption?.FilePath;

        SaveNowCommand = new RelayCommand(() => SaveNow());
        ExportZipCommand = new RelayCommand(() => ExportZip());
        NewStarterCommand = new RelayCommand(ResetToStarter);
        LoadSelectedVanillaCommand = new RelayCommand(() =>
        {
            string? path = SelectedVanillaOption?.FilePath ?? SelectedVanillaFile;
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                LoadFromFile(path);
        });
        ApplyLuaTextCommand = new RelayCommand(() => ApplyLuaText(LuaPreviewText));
        ApplyAxmlTextCommand = new RelayCommand(() => ApplyAxmlText(AxmlPreviewText));

        LoadIrInternal(Ir, autoSaveNow: false, resetHistoryLabel: "Initial Starter");
    }

    private void WireChildNotifications()
    {
        Inspector.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CharacterInspectorViewModel.SelectedSkill))
            {
                Preview.ResetFrame();
                VisualCoding.RebuildTree();
                VisualCoding.RefreshPaletteAvailability();
                Preview.Refresh();
            }
            if (!string.IsNullOrEmpty(e.PropertyName))
                OnPropertyChanged(e.PropertyName);
        };

        VisualCoding.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(VisualCodingViewModel.SelectedCallback)
                or nameof(VisualCodingViewModel.SelectedBlock)
                or nameof(VisualCodingViewModel.ActiveField)
                or nameof(VisualCodingViewModel.InsertIntoSecondarySlot))
            {
                OnPropertyChanged(e.PropertyName);
            }
        };

        Preview.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(PreviewTimelineViewModel.CurrentFrame)
                or nameof(PreviewTimelineViewModel.TotalFrames)
                or nameof(PreviewTimelineViewModel.IsPlaying)
                or nameof(PreviewTimelineViewModel.FacingRight)
                or nameof(PreviewTimelineViewModel.ActiveGizmoMode)
                or nameof(PreviewTimelineViewModel.PreviewState))
            {
                OnPropertyChanged(e.PropertyName);
            }
        };

        HistoryTimeline.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(HistoryTimelineViewModel.CanUndo)
                or nameof(HistoryTimelineViewModel.CanRedo)
                or nameof(HistoryTimelineViewModel.UndoTooltip)
                or nameof(HistoryTimelineViewModel.RedoTooltip)
                or nameof(HistoryTimelineViewModel.CheckpointNameInput))
            {
                OnPropertyChanged(e.PropertyName);
            }
        };
    }

    public void ResetToStarter()
    {
        _modName = "MyMod";
        _fighterId = "newfighter";
        OnPropertyChanged(nameof(ModName));
        OnPropertyChanged(nameof(FighterId));
        LoadIrInternal(ModWorkspaceService.CreateStarterCharacter(), autoSaveNow: AutoSaveEnabled, resetHistoryLabel: "Starter Template");
        StatusMessage = "Loaded starter character template.";
    }

    public void LoadFromFile(string path)
    {
        try
        {
            CharacterIr loaded = Workspace.LoadFromFile(path);
            _fighterId = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            OnPropertyChanged(nameof(FighterId));
            LoadIrInternal(loaded, autoSaveNow: false, resetHistoryLabel: $"Loaded {Path.GetFileName(path)}");
            StatusMessage = $"Loaded '{Path.GetFileName(path)}' ({loaded.Skills.Count} skills).";
            ValidationError = string.Empty;
        }
        catch (Exception ex) { ValidationError = $"Failed to load file: {ex.Message}"; }
    }

    public bool Undo()
    {
        if (!History.TryUndo(out HistorySnapshot? target) || target == null) return false;
        RestoreSnapshotState(target);
        StatusMessage = $"Undid -> v{target.Version} ({target.Description})";
        return true;
    }

    public bool Redo()
    {
        if (!History.TryRedo(out HistorySnapshot? target) || target == null) return false;
        RestoreSnapshotState(target);
        StatusMessage = $"Redid -> v{target.Version} ({target.Description})";
        return true;
    }

    public void CreateCheckpoint(string? label = null)
    {
        string axml = string.IsNullOrEmpty(AxmlPreviewText) ? _translator.IrToAvaloniaXml(Ir) : AxmlPreviewText;
        string desc = string.IsNullOrWhiteSpace(label) ? $"Checkpoint ({Ir.Skills.Count} skills)" : label;
        History.Record(desc, axml, ModName, FighterId, SelectedSkill?.Name, SelectedPart?.Name, SelectedCallback, isCheckpoint: true);
        StatusMessage = $"Saved checkpoint: {desc}";
    }

    public bool RestoreVersion(int version)
    {
        if (!History.TryFindVersion(version, out HistorySnapshot? snap) || snap == null) return false;
        RestoreSnapshotState(snap);
        RecordSnapshot($"Restore v{snap.Version}: {snap.Description}");
        StatusMessage = $"Restored version v{snap.Version} ({snap.Description}).";
        return true;
    }

    public void BeginGizmoDrag() => History.BeginTransaction();

    public void EndGizmoDrag()
    {
        if (!History.IsInTransaction) return;
        string axml = string.IsNullOrEmpty(AxmlPreviewText) ? _translator.IrToAvaloniaXml(Ir) : AxmlPreviewText;
        History.CommitTransaction($"Gizmo: {ActiveGizmoMode}", axml, ModName, FighterId, SelectedSkill?.Name, SelectedPart?.Name, SelectedCallback);
        TriggerAutoSaveIfEnabled();
    }

    private void RestoreSnapshotState(HistorySnapshot snap)
    {
        CharacterIr restored = _translator.AvaloniaXmlToIr(snap.Axml);
        _suppressHistory = true;
        try
        {
            _modName = snap.ModName;
            _fighterId = snap.FighterId;
            OnPropertyChanged(nameof(ModName));
            OnPropertyChanged(nameof(FighterId));
            LoadIrInternal(restored, autoSaveNow: AutoSaveEnabled, resetHistoryLabel: null,
                preferredSkill: snap.SelectedSkillName, preferredPart: snap.SelectedPartName, preferredCallback: snap.SelectedCallback);
        }
        finally { _suppressHistory = false; }
        ValidationError = string.Empty;
    }

    private void LoadIrInternal(
        CharacterIr ir,
        bool autoSaveNow,
        string? resetHistoryLabel,
        string? preferredSkill = null,
        string? preferredPart = null,
        CallbackContext? preferredCallback = null)
    {
        _suppressAutoSave = true;
        _suppressHistory = true;
        try
        {
            Ir = ir;
            BlockIdAssigner.EnsureDeterministicIds(Ir);
            Inspector.NotifyPhysicsChanged();
            Inspector.RebuildCollections(preferredPart, preferredSkill);
            if (preferredCallback.HasValue)
                VisualCoding.SelectedCallback = preferredCallback.Value;

            VisualCoding.RebuildTree();
            VisualCoding.RefreshPaletteAvailability();
            RefreshCodePreviews();
            Preview.Refresh();
        }
        finally
        {
            _suppressAutoSave = false;
            _suppressHistory = false;
        }

        if (resetHistoryLabel != null)
            History.Reset(resetHistoryLabel, AxmlPreviewText, ModName, FighterId, SelectedSkill?.Name, SelectedPart?.Name, SelectedCallback);

        if (autoSaveNow) FlushAutoSave();
    }

    public List<ActionBlock>? GetActiveCallbackList() => VisualCoding.GetActiveCallbackList();
    public void RefreshPaletteAvailability() => VisualCoding.RefreshPaletteAvailability();
    public bool TryAddBlock(BlockType childType, out string error) => VisualCoding.TryAddBlock(childType, out error);
    public void DeleteSelectedBlock() => VisualCoding.DeleteSelectedBlock();
    public void MoveSelectedBlock(int delta) => VisualCoding.MoveSelectedBlock(delta);
    public void InsertVariableIntoActiveField(string? token) => VisualCoding.InsertVariableIntoActiveField(token);

    public void ApplyHitboxGizmo(double xOff, double yOff, double widthPct, double heightPct) =>
        Inspector.ApplyHitboxGizmo(xOff, yOff, widthPct, heightPct);

    public void ApplyPartOffsetGizmo(double offsetX, double offsetY) =>
        Inspector.ApplyPartOffsetGizmo(offsetX, offsetY);

    public void ApplyHurtboxGizmo(double widthPct, double heightPct) =>
        Inspector.ApplyHurtboxGizmo(widthPct, heightPct);

    public bool ApplyLuaText(string luaText) => ApplySourceText(isLua: true, luaText);
    public bool ApplyAxmlText(string axmlText) => ApplySourceText(isLua: false, axmlText);

    private bool ApplySourceText(bool isLua, string text)
    {
        string kind = isLua ? "Lua" : "AXML";
        try
        {
            CharacterIr parsed = isLua ? _translator.LuaToIr(text) : _translator.AvaloniaXmlToIr(text);
            List<string> issues = BlockConnectionRules.ValidateTree(parsed);
            if (issues.Count > 0) { ValidationError = string.Join("; ", issues); return false; }
            ValidationError = string.Empty;
            LoadIrInternal(parsed, autoSaveNow: AutoSaveEnabled, resetHistoryLabel: null,
                preferredSkill: SelectedSkill?.Name, preferredPart: SelectedPart?.Name, preferredCallback: SelectedCallback);
            RecordSnapshot($"Apply {kind} Code");
            StatusMessage = $"Applied {kind} code cleanly.";
            return true;
        }
        catch (Exception ex) { ValidationError = $"{kind} parse error: {ex.Message}"; return false; }
    }

    public void NotifyIrMutated() => NotifyIrMutated("Edit");

    public void NotifyIrMutated(string reason)
    {
        BlockIdAssigner.EnsureDeterministicIds(Ir);
        VisualCoding.RefreshVariableList();
        RefreshCodePreviews();
        Preview.Refresh();
        RecordSnapshot(reason);
        TriggerAutoSaveIfEnabled();
    }

    private void RecordSnapshot(string reason)
    {
        if (_suppressHistory) return;
        History.Record(reason, AxmlPreviewText, ModName, FighterId, SelectedSkill?.Name, SelectedPart?.Name, SelectedCallback);
    }

    private void RefreshCodePreviews()
    {
        LuaPreviewText = _translator.IrToLua(Ir);
        AxmlPreviewText = _translator.IrToAvaloniaXml(Ir);
    }

    private void TriggerAutoSaveIfEnabled()
    {
        if (_suppressAutoSave || !AutoSaveEnabled || History.IsInTransaction) return;
        FlushAutoSave();
    }

    public ModSaveResult FlushAutoSave() => SaveNow(isAuto: true);

    public ModSaveResult SaveNow(bool isAuto = false)
    {
        ModSaveResult res = Workspace.SaveMod(ModName, FighterId, Ir);
        LastSavedDirectory = res.ModDirectory;
        LastSaveLuaPath = res.LuaPath;
        LastSaveAxmlPath = res.AxmlPath;
        StatusMessage = $"{(isAuto ? "Auto-saved" : "Saved")} to Mods/{ModWorkspaceService.SanitizeSegment(ModName, "MyMod")}/Scripts/characters/{Path.GetFileName(res.LuaPath)}";
        return res;
    }

    public string ExportZip()
    {
        FlushAutoSave();
        string zipPath = Workspace.ExportModZip(ModName);
        StatusMessage = $"Exported mod archive: {Path.GetFileName(zipPath)}";
        return zipPath;
    }
}
