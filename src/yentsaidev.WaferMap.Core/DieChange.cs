namespace YentsaiDev.WaferMap;

/// <summary>One die's change, reported by <see cref="Wafer.DiesChanged"/>.</summary>
public readonly struct DieChange
{
    internal DieChange(Die die, int? oldBin, int? newBin)
    {
        Die = die;
        OldBin = oldBin;
        NewBin = newBin;
    }

    /// <summary>Gets the die, already in its new state.</summary>
    public Die Die { get; }

    /// <summary>Gets the bin before the change.</summary>
    public int? OldBin { get; }

    /// <summary>Gets the bin after the change. Equal to <see cref="OldBin"/> for <see cref="DieChangeReason.Lock"/>.</summary>
    public int? NewBin { get; }
}
