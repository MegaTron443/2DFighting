using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.ViewModels;

/// <summary>
/// Manages visual block trees, category-filtered palette rules, callback selection, and variable insertion.
/// </summary>
public sealed class VisualCodingViewModel : ObservableObject
{
    private readonly Func<CharacterIr> _getIr;
    private readonly Func<SkillItemViewModel?> _getSkill;
    private readonly Action<string> _onMutated;
    private readonly Action<string> _setValidationError;

    private CallbackContext _selectedCallback = CallbackContext.OnCustomLogic;
    private VisualBlockNodeViewModel? _selectedBlock;
    private BlockFieldItem? _activeField;
    private bool _insertIntoSecondarySlot;
    private string _selectedPaletteCategory = "All";

    public ObservableCollection<VisualBlockNodeViewModel> RootBlocks { get; } = new();
    public ObservableCollection<BlockPaletteItemViewModel> PaletteItems { get; } = new();
    public ObservableCollection<BlockPaletteItemViewModel> FilteredPaletteItems { get; } = new();
    public ObservableCollection<string> AvailableVariables { get; } = new();

    public IReadOnlyList<CallbackContext> CallbackOptions { get; } = new[]
    {
        CallbackContext.OnCustomLogic,
        CallbackContext.OnHit,
        CallbackContext.OnCounter,
        CallbackContext.OnBlockBreak,
        CallbackContext.OnPassive
    };

    public IReadOnlyList<string> PaletteCategories { get; } = new[]
    {
        "All", "Flow", "Anim", "Physics", "Combat", "Raw"
    };

    public CallbackContext SelectedCallback
    {
        get => _selectedCallback;
        set
        {
            if (SetProperty(ref _selectedCallback, value))
            {
                SelectedBlock = null;
                RebuildTree();
                RefreshPaletteAvailability();
                OnPropertyChanged(nameof(InsertTargetSummary));
            }
        }
    }

    public VisualBlockNodeViewModel? SelectedBlock
    {
        get => _selectedBlock;
        set
        {
            if (_selectedBlock != null) _selectedBlock.IsSelected = false;
            if (SetProperty(ref _selectedBlock, value))
            {
                if (_selectedBlock != null) _selectedBlock.IsSelected = true;
                RefreshPaletteAvailability();
                OnPropertyChanged(nameof(HasSelectedBlock));
                OnPropertyChanged(nameof(ShowSecondarySlotToggle));
                OnPropertyChanged(nameof(SecondarySlotLabel));
                OnPropertyChanged(nameof(InsertTargetSummary));
            }
        }
    }

    public BlockFieldItem? ActiveField
    {
        get => _activeField;
        set
        {
            if (SetProperty(ref _activeField, value))
                OnPropertyChanged(nameof(ActiveFieldLabel));
        }
    }

    public bool InsertIntoSecondarySlot
    {
        get => _insertIntoSecondarySlot;
        set
        {
            if (SetProperty(ref _insertIntoSecondarySlot, value))
            {
                RefreshPaletteAvailability();
                OnPropertyChanged(nameof(InsertTargetSummary));
            }
        }
    }

    public string SelectedPaletteCategory
    {
        get => _selectedPaletteCategory;
        set
        {
            if (SetProperty(ref _selectedPaletteCategory, value ?? "All"))
                RefreshFilteredPalette();
        }
    }

    public bool HasSelectedBlock => SelectedBlock != null;
    public bool ShowSecondarySlotToggle => SelectedBlock?.Model is IfConditionBlock or SpawnProjectileBlock;
    public string ActiveFieldLabel => ActiveField != null ? $"Target Field: {ActiveField.Label}" : "Click any block field to insert tokens";

    public string SecondarySlotLabel => SelectedBlock?.Model switch
    {
        IfConditionBlock => "Insert into Else",
        SpawnProjectileBlock => "Insert into OnHit",
        _ => "Alt Slot"
    };

    public string InsertTargetSummary
    {
        get
        {
            if (SelectedBlock == null)
                return $"Inserting into: {SelectedCallback} Root";

            string slot = SelectedBlock.Model switch
            {
                IfConditionBlock => InsertIntoSecondarySlot ? "Else" : "Then",
                SpawnProjectileBlock => InsertIntoSecondarySlot ? "OnHit" : "Trajectory",
                _ => "Body"
            };
            return $"Inserting into: {SelectedBlock.HeaderTitle} > {slot}";
        }
    }

    public RelayCommand ClearSelectedBlockCommand { get; }
    public RelayCommand DeleteSelectedBlockCommand { get; }
    public RelayCommand MoveSelectedBlockUpCommand { get; }
    public RelayCommand MoveSelectedBlockDownCommand { get; }
    public RelayCommand<BlockType> AddBlockCommand { get; }
    public RelayCommand<string> InsertVariableCommand { get; }
    public RelayCommand<string> SelectPaletteCategoryCommand { get; }

    public VisualCodingViewModel(
        Func<CharacterIr> getIr,
        Func<SkillItemViewModel?> getSkill,
        Action<string> onMutated,
        Action<string> setValidationError)
    {
        _getIr = getIr;
        _getSkill = getSkill;
        _onMutated = onMutated;
        _setValidationError = setValidationError;

        foreach (BlockType bt in Enum.GetValues<BlockType>())
            PaletteItems.Add(new BlockPaletteItemViewModel(bt));
        RefreshFilteredPalette();

        ClearSelectedBlockCommand = new RelayCommand(() => SelectedBlock = null);
        DeleteSelectedBlockCommand = new RelayCommand(DeleteSelectedBlock);
        MoveSelectedBlockUpCommand = new RelayCommand(() => MoveSelectedBlock(-1));
        MoveSelectedBlockDownCommand = new RelayCommand(() => MoveSelectedBlock(1));
        AddBlockCommand = new RelayCommand<BlockType>(bt => TryAddBlock(bt, out _));
        InsertVariableCommand = new RelayCommand<string>(InsertVariableIntoActiveField);
        SelectPaletteCategoryCommand = new RelayCommand<string>(cat => SelectedPaletteCategory = cat ?? "All");
    }

    public void RefreshFilteredPalette()
    {
        FilteredPaletteItems.Clear();
        foreach (BlockPaletteItemViewModel item in PaletteItems)
        {
            if (_selectedPaletteCategory == "All" ||
                string.Equals(item.CategoryGroup, _selectedPaletteCategory, StringComparison.Ordinal))
            {
                FilteredPaletteItems.Add(item);
            }
        }
    }

    public List<ActionBlock>? GetActiveCallbackList()
    {
        CharacterIr ir = _getIr();
        if (SelectedCallback == CallbackContext.OnPassive)
            return ir.OnPassive;

        SkillItemViewModel? skill = _getSkill();
        if (skill == null) return null;

        return SelectedCallback switch
        {
            CallbackContext.OnCustomLogic => skill.Model.OnCustomLogic,
            CallbackContext.OnHit => skill.Model.OnHit,
            CallbackContext.OnCounter => skill.Model.OnCounter,
            CallbackContext.OnBlockBreak => skill.Model.OnBlockBreak,
            _ => skill.Model.OnCustomLogic
        };
    }

    public void RebuildTree()
    {
        string? prevId = SelectedBlock?.BlockId;
        RootBlocks.Clear();
        List<ActionBlock>? list = GetActiveCallbackList();
        if (list == null) return;

        foreach (ActionBlock b in list)
            RootBlocks.Add(new VisualBlockNodeViewModel(b, SelectedCallback, () => _onMutated("Edit block field")));

        if (!string.IsNullOrEmpty(prevId))
            SelectedBlock = FindNodeById(RootBlocks, prevId);
        else
            SelectedBlock = null;
    }

    public void RefreshVariableList()
    {
        AvailableVariables.Clear();
        string[] builtins = { "player", "character", "target", "f", "dt", "player.PosX", "player.PosY", "player.IsGrounded", "FacingDir(player)" };
        foreach (string v in builtins) AvailableVariables.Add(v);
        foreach (string c in _getIr().Constants.Keys.OrderBy(k => k, StringComparer.Ordinal))
            AvailableVariables.Add(c);
    }

    public void RefreshPaletteAvailability()
    {
        BlockType? parentType = SelectedBlock?.BlockType;
        CallbackContext parentCtx = SelectedBlock?.Context ?? SelectedCallback;
        int depth = SelectedBlock != null ? SelectedBlock.Depth + 1 : 0;
        string? slot = SelectedBlock?.Model switch
        {
            SpawnProjectileBlock => InsertIntoSecondarySlot ? "OnHit" : "Trajectory",
            IfConditionBlock => InsertIntoSecondarySlot ? "Else" : "Then",
            _ => null
        };

        foreach (BlockPaletteItemViewModel item in PaletteItems)
        {
            ConnectionCheckResult check = BlockConnectionRules.CanConnect(parentCtx, parentType, item.BlockType, slot, depth);
            item.IsAllowed = check.Allowed;
            item.DisabledReason = check.Allowed ? $"Add {item.DisplayName}" : check.Reason;
        }
    }

    public bool TryAddBlock(BlockType childType, out string error)
    {
        CharacterIr ir = _getIr();
        if (SelectedBlock != null)
        {
            if (SelectedBlock.TryAddChild(childType, InsertIntoSecondarySlot, ir, out _, out error))
            {
                _setValidationError(string.Empty);
                return true;
            }
            _setValidationError(error);
            return false;
        }

        List<ActionBlock>? list = GetActiveCallbackList();
        if (list == null)
        {
            error = "Select a skill (or OnPassive) before adding blocks.";
            _setValidationError(error);
            return false;
        }

        ConnectionCheckResult check = BlockConnectionRules.CanConnect(SelectedCallback, null, childType, null, 0);
        if (!check.Allowed)
        {
            error = check.Reason;
            _setValidationError(error);
            return false;
        }

        ActionBlock created = BlockConnectionRules.CreateDefaultBlock(childType, SelectedCallback, ir);
        list.Add(created);
        SkillItemViewModel? skill = _getSkill();
        if (skill != null && SelectedCallback == CallbackContext.OnCustomLogic)
            skill.Model.IsCustomLogic = true;

        BlockIdAssigner.EnsureDeterministicIds(ir);
        RebuildTree();
        _onMutated($"Add {childType}");
        _setValidationError(string.Empty);
        error = string.Empty;
        return true;
    }

    public void DeleteSelectedBlock()
    {
        if (SelectedBlock == null) return;
        string name = SelectedBlock.HeaderTitle;
        if (SelectedBlock.ParentNode != null)
        {
            if (SelectedBlock.ParentNode.RemoveChild(SelectedBlock))
                SelectedBlock = null;
            return;
        }

        List<ActionBlock>? list = GetActiveCallbackList();
        if (list != null && list.Remove(SelectedBlock.Model))
        {
            SelectedBlock = null;
            RebuildTree();
            _onMutated($"Delete {name}");
        }
    }

    public void MoveSelectedBlock(int delta)
    {
        if (SelectedBlock == null) return;
        string targetId = SelectedBlock.BlockId;
        if (SelectedBlock.ParentNode != null)
        {
            SelectedBlock.ParentNode.MoveChild(SelectedBlock, delta);
            return;
        }

        List<ActionBlock>? list = GetActiveCallbackList();
        if (list == null) return;
        int idx = list.IndexOf(SelectedBlock.Model);
        int nextIdx = idx + delta;
        if (idx < 0 || nextIdx < 0 || nextIdx >= list.Count) return;

        ActionBlock item = list[idx];
        list.RemoveAt(idx);
        list.Insert(nextIdx, item);
        RebuildTree();
        SelectedBlock = FindNodeById(RootBlocks, targetId);
        _onMutated($"Reorder {item.Type}");
    }

    public void InsertVariableIntoActiveField(string? token)
    {
        if (ActiveField == null || string.IsNullOrEmpty(token)) return;
        ActiveField.Value = string.IsNullOrEmpty(ActiveField.Value)
            ? token
            : ActiveField.Value + " " + token;
    }

    private static VisualBlockNodeViewModel? FindNodeById(IEnumerable<VisualBlockNodeViewModel> nodes, string id)
    {
        foreach (VisualBlockNodeViewModel n in nodes)
        {
            if (string.Equals(n.BlockId, id, StringComparison.Ordinal)) return n;
            VisualBlockNodeViewModel? found = FindNodeById(n.Children, id) ?? FindNodeById(n.SecondaryChildren, id);
            if (found != null) return found;
        }
        return null;
    }
}
