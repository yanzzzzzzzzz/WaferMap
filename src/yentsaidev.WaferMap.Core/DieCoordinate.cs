using System;
using System.Globalization;

namespace YentsaiDev.WaferMap;

/// <summary>
/// The data coordinate of a die, as numbered by the equipment or by <see cref="WaferBuilder"/>.
/// Values may be negative; the origin is arbitrary.
/// </summary>
public readonly struct DieCoordinate : IEquatable<DieCoordinate>
{
    /// <summary>Initializes a new instance of the <see cref="DieCoordinate"/> struct.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    public DieCoordinate(int x, int y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Gets the column.</summary>
    public int X { get; }

    /// <summary>Gets the row.</summary>
    public int Y { get; }

    /// <summary>Compares two coordinates for equality.</summary>
    /// <param name="left">The first coordinate.</param>
    /// <param name="right">The second coordinate.</param>
    /// <returns><see langword="true"/> when both columns and rows are equal.</returns>
    public static bool operator ==(DieCoordinate left, DieCoordinate right) => left.Equals(right);

    /// <summary>Compares two coordinates for inequality.</summary>
    /// <param name="left">The first coordinate.</param>
    /// <param name="right">The second coordinate.</param>
    /// <returns><see langword="true"/> when the columns or rows differ.</returns>
    public static bool operator !=(DieCoordinate left, DieCoordinate right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(DieCoordinate other) => X == other.X && Y == other.Y;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is DieCoordinate other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => unchecked((X * 397) ^ Y);

    /// <inheritdoc/>
    public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0}, {1})", X, Y);
}
