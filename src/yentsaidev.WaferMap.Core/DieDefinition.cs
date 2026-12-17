namespace YentsaiDev.WaferMap;

/// <summary>
/// Describes one die when building a wafer from a list, for example from equipment output.
/// See <see cref="WaferBuilder.FromDies"/>.
/// </summary>
public sealed class DieDefinition
{
    private int? _currentBin;
    private bool _hasCurrentBin;

    /// <summary>Initializes a new instance of the <see cref="DieDefinition"/> class.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    public DieDefinition(int x, int y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Gets the column.</summary>
    public int X { get; }

    /// <summary>Gets the row.</summary>
    public int Y { get; }

    /// <summary>Gets or sets the bin the equipment reported; <see langword="null"/> when untested.</summary>
    public int? OriginalBin { get; set; }

    /// <summary>
    /// Gets or sets the bin the die has now. Until set, it is the same as <see cref="OriginalBin"/>.
    /// </summary>
    public int? CurrentBin
    {
        get
        {
            return _hasCurrentBin ? _currentBin : OriginalBin;
        }

        set
        {
            _currentBin = value;
            _hasCurrentBin = true;
        }
    }

    /// <summary>Gets or sets a value indicating whether the die is only partly inside the usable area.</summary>
    public bool IsEdge { get; set; }

    /// <summary>Gets or sets a value indicating whether the die is locked against bin changes.</summary>
    public bool IsLocked { get; set; }
}
