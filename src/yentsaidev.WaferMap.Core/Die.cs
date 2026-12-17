namespace YentsaiDev.WaferMap;

/// <summary>
/// One die on a <see cref="Wafer"/>. Read-only to callers: change it through the methods on
/// <see cref="Wafer"/>, so every change goes into the undo history and raises <see cref="Wafer.DiesChanged"/>.
/// </summary>
public sealed class Die
{
    internal Die(DieCoordinate coordinate, int? originalBin, int? currentBin, bool isEdge, bool isLocked)
    {
        Coordinate = coordinate;
        OriginalBin = originalBin;
        CurrentBin = currentBin;
        IsEdge = isEdge;
        IsLocked = isLocked;
    }

    /// <summary>Gets the data coordinate.</summary>
    public DieCoordinate Coordinate { get; }

    /// <summary>Gets the column.</summary>
    public int X => Coordinate.X;

    /// <summary>Gets the row.</summary>
    public int Y => Coordinate.Y;

    /// <summary>Gets the bin the equipment reported, or <see langword="null"/> for a blank map.</summary>
    public int? OriginalBin { get; }

    /// <summary>Gets the bin the die has now, or <see langword="null"/> when not yet marked.</summary>
    public int? CurrentBin { get; internal set; }

    /// <summary>Gets a value indicating whether the die is only partly inside the usable area.</summary>
    public bool IsEdge { get; }

    /// <summary>Gets a value indicating whether the die is locked against bin changes.</summary>
    public bool IsLocked { get; internal set; }

    /// <summary>Gets a value indicating whether <see cref="CurrentBin"/> differs from <see cref="OriginalBin"/>.</summary>
    public bool IsModified => CurrentBin != OriginalBin;

    /// <inheritdoc/>
    public override string ToString() => $"{Coordinate} bin {CurrentBin?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"}";
}
