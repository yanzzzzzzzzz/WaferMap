using System;
using System.Globalization;

namespace YentsaiDev.WaferMap;

/// <summary>
/// A physical position on the wafer in millimeters, relative to the wafer center,
/// as seen in the unrotated view: X grows to the right and Y grows downward.
/// </summary>
public readonly struct PointMm : IEquatable<PointMm>
{
    /// <summary>Initializes a new instance of the <see cref="PointMm"/> struct.</summary>
    /// <param name="x">The horizontal offset from the wafer center, in millimeters; positive is right.</param>
    /// <param name="y">The vertical offset from the wafer center, in millimeters; positive is down.</param>
    public PointMm(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Gets the horizontal offset from the wafer center, in millimeters; positive is right.</summary>
    public double X { get; }

    /// <summary>Gets the vertical offset from the wafer center, in millimeters; positive is down.</summary>
    public double Y { get; }

    /// <summary>Compares two points for equality.</summary>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns><see langword="true"/> when both coordinates are equal.</returns>
    public static bool operator ==(PointMm left, PointMm right) => left.Equals(right);

    /// <summary>Compares two points for inequality.</summary>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns><see langword="true"/> when either coordinate differs.</returns>
    public static bool operator !=(PointMm left, PointMm right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(PointMm other) => X.Equals(other.X) && Y.Equals(other.Y);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is PointMm other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => unchecked((X.GetHashCode() * 397) ^ Y.GetHashCode());

    /// <inheritdoc/>
    public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0} mm, {1} mm)", X, Y);
}
