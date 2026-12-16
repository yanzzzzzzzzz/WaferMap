using System;
using System.Globalization;

namespace YentsaiDev.WaferMap;

/// <summary>
/// An RGBA color that does not depend on any UI framework.
/// UI packages convert it to <c>System.Drawing.Color</c>, <c>System.Windows.Media.Color</c> or <c>SKColor</c>.
/// </summary>
public readonly struct WaferColor : IEquatable<WaferColor>
{
    /// <summary>Initializes a new instance of the <see cref="WaferColor"/> struct.</summary>
    /// <param name="r">Red component.</param>
    /// <param name="g">Green component.</param>
    /// <param name="b">Blue component.</param>
    /// <param name="a">Alpha component; 255 is fully opaque.</param>
    public WaferColor(byte r, byte g, byte b, byte a = 255)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    /// <summary>Gets the red component.</summary>
    public byte R { get; }

    /// <summary>Gets the green component.</summary>
    public byte G { get; }

    /// <summary>Gets the blue component.</summary>
    public byte B { get; }

    /// <summary>Gets the alpha component; 255 is fully opaque.</summary>
    public byte A { get; }

    /// <summary>Compares two colors for equality.</summary>
    /// <param name="left">The first color.</param>
    /// <param name="right">The second color.</param>
    /// <returns><see langword="true"/> when all components are equal.</returns>
    public static bool operator ==(WaferColor left, WaferColor right) => left.Equals(right);

    /// <summary>Compares two colors for inequality.</summary>
    /// <param name="left">The first color.</param>
    /// <param name="right">The second color.</param>
    /// <returns><see langword="true"/> when any component differs.</returns>
    public static bool operator !=(WaferColor left, WaferColor right) => !left.Equals(right);

    /// <summary>
    /// Parses <c>#RRGGBB</c> or <c>#AARRGGBB</c> (the same alpha-first order as WinForms and WPF).
    /// The leading <c>#</c> is optional.
    /// </summary>
    /// <param name="hex">The text to parse.</param>
    /// <returns>The parsed color.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="hex"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="hex"/> is not a valid color.</exception>
    public static WaferColor FromHex(string hex)
    {
        if (hex is null)
        {
            throw new ArgumentNullException(nameof(hex));
        }

        if (!TryFromHex(hex, out WaferColor color))
        {
            throw new FormatException($"'{hex}' is not a valid color. Expected #RRGGBB or #AARRGGBB.");
        }

        return color;
    }

    /// <summary>Tries to parse <c>#RRGGBB</c> or <c>#AARRGGBB</c>.</summary>
    /// <param name="hex">The text to parse.</param>
    /// <param name="color">The parsed color, or <see langword="default"/> when parsing fails.</param>
    /// <returns><see langword="true"/> when <paramref name="hex"/> is a valid color.</returns>
    public static bool TryFromHex(string? hex, out WaferColor color)
    {
        color = default;
        if (hex is null)
        {
            return false;
        }

        string digits = hex.StartsWith("#", StringComparison.Ordinal) ? hex.Substring(1) : hex;
        if ((digits.Length != 6 && digits.Length != 8)
            || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
        {
            return false;
        }

        byte a = digits.Length == 8 ? (byte)(value >> 24) : (byte)255;
        color = new WaferColor((byte)(value >> 16), (byte)(value >> 8), (byte)value, a);
        return true;
    }

    /// <summary>Formats as <c>#RRGGBB</c> when opaque, otherwise <c>#AARRGGBB</c>.</summary>
    /// <returns>The color as hexadecimal text.</returns>
    public string ToHex() => A == 255
        ? string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", R, G, B)
        : string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}{3:X2}", A, R, G, B);

    /// <inheritdoc/>
    public bool Equals(WaferColor other) => R == other.R && G == other.G && B == other.B && A == other.A;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is WaferColor other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => (A << 24) | (R << 16) | (G << 8) | B;

    /// <inheritdoc/>
    public override string ToString() => ToHex();
}
