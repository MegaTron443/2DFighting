using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TwoDFighting.Avalonia.Services;

namespace TwoDFighting.Avalonia.ViewModels;

/// <summary>
/// Presentation ViewModel wrapping <see cref="DocumentHistoryService"/> for the History toolbar and panel.
/// </summary>
public sealed class HistoryTimelineViewModel : ObservableObject
{
    private string _checkpointNameInput = string.Empty;

    public DocumentHistoryService Service { get; }
    public ObservableCollection<HistoryItemViewModel> Items { get; } = new();

    public bool CanUndo => Service.CanUndo;
    public bool CanRedo => Service.CanRedo;
    public string UndoTooltip => Service.CanUndo && Service.Current != null
        ? $"Undo: {Service.Current.Description} (Ctrl+Z)"
        : "Nothing to undo (Ctrl+Z)";
    public string RedoTooltip => Service.CanRedo && Service.NextRedo != null
        ? $"Redo: {Service.NextRedo.Description} (Ctrl+Y)"
        : "Nothing to redo (Ctrl+Y)";

    public string CheckpointNameInput
    {
        get => _checkpointNameInput;
        set => SetProperty(ref _checkpointNameInput, value ?? string.Empty);
    }

    public RelayCommand UndoCommand { get; }
    public RelayCommand RedoCommand { get; }
    public RelayCommand CreateCheckpointCommand { get; }
    public RelayCommand<int> RestoreVersionCommand { get; }

    public HistoryTimelineViewModel(
        DocumentHistoryService service,
        Func<bool> undoAction,
        Func<bool> redoAction,
        Action<string?> checkpointAction,
        Func<int, bool> restoreAction)
    {
        Service = service;
        UndoCommand = new RelayCommand(() => undoAction());
        RedoCommand = new RelayCommand(() => redoAction());
        CreateCheckpointCommand = new RelayCommand(() =>
        {
            string? label = string.IsNullOrWhiteSpace(CheckpointNameInput) ? null : CheckpointNameInput.Trim();
            checkpointAction(label);
            CheckpointNameInput = string.Empty;
        });
        RestoreVersionCommand = new RelayCommand<int>(ver => restoreAction(ver));

        Service.Changed += Refresh;
    }

    public void Refresh()
    {
        Items.Clear();
        int currentVersion = Service.Current?.Version ?? -1;
        var seen = new HashSet<int>();
        var merged = new List<HistorySnapshot>();

        foreach (HistorySnapshot s in Service.UndoEntries)
        {
            if (seen.Add(s.Version)) merged.Add(s);
        }
        foreach (HistorySnapshot cp in Service.Checkpoints)
        {
            if (seen.Add(cp.Version)) merged.Add(cp);
        }

        foreach (HistorySnapshot s in merged.OrderByDescending(x => x.Version))
        {
            Items.Add(new HistoryItemViewModel(s.Version, s.Description, s.Timestamp, s.IsCheckpoint, s.Version == currentVersion));
        }

        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(UndoTooltip));
        OnPropertyChanged(nameof(RedoTooltip));
    }
}
