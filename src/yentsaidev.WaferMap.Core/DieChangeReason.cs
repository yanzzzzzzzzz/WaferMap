namespace YentsaiDev.WaferMap;

/// <summary>Why dies changed, reported by <see cref="Wafer.DiesChanged"/>.</summary>
public enum DieChangeReason
{
    /// <summary>A bin was set through <see cref="Wafer.SetBin(int, int, int?)"/> or <see cref="Wafer.SetBins"/>.</summary>
    Edit,

    /// <summary>An edit was undone.</summary>
    Undo,

    /// <summary>An undone edit was redone.</summary>
    Redo,

    /// <summary>The lock state changed through <see cref="Wafer.SetLocked"/>; bins are unchanged.</summary>
    Lock,
}
