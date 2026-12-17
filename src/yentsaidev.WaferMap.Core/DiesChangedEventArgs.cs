using System;
using System.Collections.Generic;

namespace YentsaiDev.WaferMap;

/// <summary>Data for <see cref="Wafer.DiesChanged"/>. One event covers a whole edit, undo or redo.</summary>
public sealed class DiesChangedEventArgs : EventArgs
{
    internal DiesChangedEventArgs(DieChangeReason reason, IReadOnlyList<DieChange> changes)
    {
        Reason = reason;
        Changes = changes;
    }

    /// <summary>Gets why the dies changed.</summary>
    public DieChangeReason Reason { get; }

    /// <summary>Gets the changed dies; never empty.</summary>
    public IReadOnlyList<DieChange> Changes { get; }
}
