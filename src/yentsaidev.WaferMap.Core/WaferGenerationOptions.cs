using System;

namespace YentsaiDev.WaferMap;

/// <summary>How <see cref="WaferBuilder.FromGeometry"/> lays out and numbers the dies.</summary>
public sealed class WaferGenerationOptions
{
    private double _gridOffsetXMm;
    private double _gridOffsetYMm;

    /// <summary>Gets or sets which die is numbered (0, 0). The default is <see cref="OriginLocation.TopLeft"/>.</summary>
    public OriginLocation Origin { get; set; } = OriginLocation.TopLeft;

    /// <summary>Gets or sets the direction in which X grows. The default is <see cref="XAxisDirection.Right"/>.</summary>
    public XAxisDirection XAxis { get; set; } = XAxisDirection.Right;

    /// <summary>Gets or sets the direction in which Y grows. The default is <see cref="YAxisDirection.Down"/>.</summary>
    public YAxisDirection YAxis { get; set; } = YAxisDirection.Down;

    /// <summary>
    /// Gets or sets where one die center sits horizontally, relative to the wafer center. 0 puts a die on the center;
    /// half the pitch puts a street there.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a finite number.</exception>
    public double GridOffsetXMm
    {
        get => _gridOffsetXMm;
        set => _gridOffsetXMm = RequireFinite(value);
    }

    /// <summary>
    /// Gets or sets where one die center sits vertically, relative to the wafer center; positive is down.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a finite number.</exception>
    public double GridOffsetYMm
    {
        get => _gridOffsetYMm;
        set => _gridOffsetYMm = RequireFinite(value);
    }

    private static double RequireFinite(double value) => double.IsNaN(value) || double.IsInfinity(value)
        ? throw new ArgumentOutOfRangeException(nameof(value), value, "Value must be a finite number.")
        : value;
}
