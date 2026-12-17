namespace YentsaiDev.WaferMap;

/// <summary>
/// Ties die data coordinates to physical positions: one reference die has a known center,
/// and the axis directions say which way the numbering grows. Immutable.
/// </summary>
public sealed class WaferCoordinateSystem
{
    /// <summary>Initializes a new instance of the <see cref="WaferCoordinateSystem"/> class.</summary>
    /// <param name="referenceDie">A die whose physical center is known.</param>
    /// <param name="referenceCenterMm">The center of <paramref name="referenceDie"/>, relative to the wafer center.</param>
    /// <param name="xAxis">The direction in which X grows.</param>
    /// <param name="yAxis">The direction in which Y grows.</param>
    public WaferCoordinateSystem(
        DieCoordinate referenceDie,
        PointMm referenceCenterMm,
        XAxisDirection xAxis = XAxisDirection.Right,
        YAxisDirection yAxis = YAxisDirection.Down)
    {
        ReferenceDie = referenceDie;
        ReferenceCenterMm = referenceCenterMm;
        XAxis = xAxis;
        YAxis = yAxis;
    }

    /// <summary>Gets a die whose physical center is known.</summary>
    public DieCoordinate ReferenceDie { get; }

    /// <summary>Gets the center of <see cref="ReferenceDie"/>, relative to the wafer center.</summary>
    public PointMm ReferenceCenterMm { get; }

    /// <summary>Gets the direction in which X grows.</summary>
    public XAxisDirection XAxis { get; }

    /// <summary>Gets the direction in which Y grows.</summary>
    public YAxisDirection YAxis { get; }

    internal int SignX => XAxis == XAxisDirection.Right ? 1 : -1;

    internal int SignY => YAxis == YAxisDirection.Down ? 1 : -1;
}
