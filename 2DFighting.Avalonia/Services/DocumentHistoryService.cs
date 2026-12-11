using System;
using System.Collections.Generic;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.Services;

public sealed record HistorySnapshot(
    int Version,
    DateTimeOffset Timestamp,
    string Description,
    string Axml,
    string ModName,
    string FighterId,
    string? SelectedSkillName,
    string? SelectedPartName,
    CallbackContext SelectedCallback,
    bool IsCheckpoint);

/// <summary>
/// Manages undo/redo snapshot history, named checkpoints, and gizmo drag coalescing for the character editor.
/// </summary>
public sealed class DocumentHistoryService
{
    private readonly List<HistorySnapshot> _undoStack = new();
    private readonly List<HistorySnapshot> _redoStack = new();
    private readonly List<HistorySnapshot> _checkpoints = new();
    private bool _inTransaction;
    private int _nextVersion = 1;

    public int MaxHistory { get; }

    public bool CanUndo => _undoStack.Count > 1;
    public bool CanRedo => _redoStack.Count > 0;
    public bool IsInTransaction => _inTransaction;
    public HistorySnapshot? Current => _undoStack.Count > 0 ? _undoStack[^1] : null;
    public HistorySnapshot? Previous => _undoStack.Count > 1 ? _undoStack[^2] : null;
    public HistorySnapshot? NextRedo => _redoStack.Count > 0 ? _redoStack[^1] : null;

    public IReadOnlyList<HistorySnapshot> UndoEntries => _undoStack;
    public IReadOnlyList<HistorySnapshot> RedoEntries => _redoStack;
    public IReadOnlyList<HistorySnapshot> Checkpoints => _checkpoints;

    public event Action? Changed;

    public DocumentHistoryService(int maxHistory = 100)
    {
        MaxHistory = Math.Max(10, maxHistory);
    }

    public void Reset(
        string description,
        string axml,
        string modName,
        string fighterId,
        string? selectedSkillName,
        string? selectedPartName,
        CallbackContext selectedCallback)
    {
        _undoStack.Clear();
        _redoStack.Clear();
        _checkpoints.Clear();
        _inTransaction = false;
        _nextVersion = 1;

        var baseline = new HistorySnapshot(
            _nextVersion++,
            DateTimeOffset.Now,
            description,
            axml,
            modName,
            fighterId,
            selectedSkillName,
            selectedPartName,
            selectedCallback,
            IsCheckpoint: false);

        _undoStack.Add(baseline);
        Changed?.Invoke();
    }

    public void Record(
        string description,
        string axml,
        string modName,
        string fighterId,
        string? selectedSkillName,
        string? selectedPartName,
        CallbackContext selectedCallback,
        bool isCheckpoint = false)
    {
        if (_inTransaction && !isCheckpoint)
            return;

        HistorySnapshot? current = Current;
        if (!isCheckpoint &&
            current != null &&
            string.Equals(current.Axml, axml, StringComparison.Ordinal) &&
            string.Equals(current.ModName, modName, StringComparison.Ordinal) &&
            string.Equals(current.FighterId, fighterId, StringComparison.Ordinal))
        {
            return;
        }

        if (!isCheckpoint)
            _redoStack.Clear();

        var snap = new HistorySnapshot(
            _nextVersion++,
            DateTimeOffset.Now,
            string.IsNullOrWhiteSpace(description) ? "Edit" : description,
            axml,
            modName,
            fighterId,
            selectedSkillName,
            selectedPartName,
            selectedCallback,
            isCheckpoint);

        _undoStack.Add(snap);
        if (isCheckpoint)
            _checkpoints.Add(snap);

        while (_undoStack.Count > MaxHistory)
            _undoStack.RemoveAt(0);

        Changed?.Invoke();
    }

    public void BeginTransaction()
    {
        _inTransaction = true;
    }

    public void CommitTransaction(
        string description,
        string axml,
        string modName,
        string fighterId,
        string? selectedSkillName,
        string? selectedPartName,
        CallbackContext selectedCallback)
    {
        _inTransaction = false;
        Record(description, axml, modName, fighterId, selectedSkillName, selectedPartName, selectedCallback);
    }

    public bool TryUndo(out HistorySnapshot? target)
    {
        if (_undoStack.Count <= 1)
        {
            target = null;
            return false;
        }

        HistorySnapshot popped = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        _redoStack.Add(popped);
        target = _undoStack[^1];
        Changed?.Invoke();
        return true;
    }

    public bool TryRedo(out HistorySnapshot? target)
    {
        if (_redoStack.Count == 0)
        {
            target = null;
            return false;
        }

        HistorySnapshot popped = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        _undoStack.Add(popped);
        target = popped;
        Changed?.Invoke();
        return true;
    }

    public bool TryFindVersion(int version, out HistorySnapshot? target)
    {
        for (int i = _checkpoints.Count - 1; i >= 0; i--)
        {
            if (_checkpoints[i].Version == version)
            {
                target = _checkpoints[i];
                return true;
            }
        }
        for (int i = _undoStack.Count - 1; i >= 0; i--)
        {
            if (_undoStack[i].Version == version)
            {
                target = _undoStack[i];
                return true;
            }
        }
        for (int i = _redoStack.Count - 1; i >= 0; i--)
        {
            if (_redoStack[i].Version == version)
            {
                target = _redoStack[i];
                return true;
            }
        }
        target = null;
        return false;
    }
}
