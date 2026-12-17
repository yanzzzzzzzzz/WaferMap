using System;
using System.Collections.Generic;

namespace YentsaiDev.WaferMap;

/// <summary>
/// Undo and redo of bin edits on one <see cref="Wafer"/>. Locked dies are skipped when undoing or redoing.
/// </summary>
public sealed class WaferHistory
{
    /// <summary>The default value of <see cref="MaxDepth"/>.</summary>
    public const int DefaultMaxDepth = 1000;

    private readonly Wafer _wafer;
    private readonly List<BinEdit> _undo = [];
    private readonly List<BinEdit> _redo = [];
    private int _maxDepth = DefaultMaxDepth;

    internal WaferHistory(Wafer wafer)
    {
        _wafer = wafer;
    }

    /// <summary>Occurs when <see cref="CanUndo"/>, <see cref="CanRedo"/> or the step counts may have changed.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets or sets how many edits can be undone. Older edits are dropped. 0 turns the history off.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public int MaxDepth
    {
        get
        {
            return _maxDepth;
        }

        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "MaxDepth must not be negative.");
            }

            _maxDepth = value;
            if (Trim())
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Gets a value indicating whether there is an edit to undo.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Gets a value indicating whether there is an undone edit to redo.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Gets how many edits can be undone.</summary>
    public int UndoCount => _undo.Count;

    /// <summary>Gets how many edits can be redone.</summary>
    public int RedoCount => _redo.Count;

    /// <summary>Undoes the most recent edit.</summary>
    /// <returns><see langword="false"/> when there was nothing to undo.</returns>
    public bool Undo()
    {
        if (!CanUndo)
        {
            return false;
        }

        BinEdit edit = Pop(_undo);
        _redo.Add(edit);
        _wafer.ApplyBins(edit.Dies, edit.OldBins, DieChangeReason.Undo);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Redoes the most recently undone edit.</summary>
    /// <returns><see langword="false"/> when there was nothing to redo.</returns>
    public bool Redo()
    {
        if (!CanRedo)
        {
            return false;
        }

        BinEdit edit = Pop(_redo);
        _undo.Add(edit);
        _wafer.ApplyBins(edit.Dies, edit.NewBins, DieChangeReason.Redo);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Forgets all edits. The dies keep their current bins.</summary>
    public void Clear()
    {
        if (_undo.Count == 0 && _redo.Count == 0)
        {
            return;
        }

        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void Push(BinEdit edit)
    {
        _redo.Clear();
        _undo.Add(edit);
        Trim();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static BinEdit Pop(List<BinEdit> stack)
    {
        BinEdit edit = stack[stack.Count - 1];
        stack.RemoveAt(stack.Count - 1);
        return edit;
    }

    private bool Trim()
    {
        int excess = _undo.Count - _maxDepth;
        if (excess > 0)
        {
            _undo.RemoveRange(0, excess);
        }

        if (_maxDepth == 0 && _redo.Count > 0)
        {
            _redo.Clear();
            return true;
        }

        return excess > 0;
    }
}
