using System;

namespace YentsaiDev.WaferMap;

/// <summary>
/// A classification a die can be marked with, such as OK or NG-Scratch.
/// </summary>
public sealed class Bin
{
    /// <summary>Initializes a new instance of the <see cref="Bin"/> class.</summary>
    /// <param name="code">The unique code of the bin within its <see cref="BinTable"/>.</param>
    /// <param name="name">The display name, such as <c>OK</c>.</param>
    /// <param name="color">The color used to draw dies in this bin.</param>
    /// <param name="isPass">Whether dies in this bin count as good when computing yield.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    public Bin(int code, string name, WaferColor color, bool isPass)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (name.Trim().Length == 0)
        {
            throw new ArgumentException("Bin name must not be empty.", nameof(name));
        }

        Code = code;
        Name = name;
        Color = color;
        IsPass = isPass;
    }

    /// <summary>Gets the unique code of the bin within its <see cref="BinTable"/>.</summary>
    public int Code { get; }

    /// <summary>Gets the display name.</summary>
    public string Name { get; }

    /// <summary>Gets the color used to draw dies in this bin.</summary>
    public WaferColor Color { get; }

    /// <summary>Gets a value indicating whether dies in this bin count as good when computing yield.</summary>
    public bool IsPass { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{Code}: {Name}";
}
