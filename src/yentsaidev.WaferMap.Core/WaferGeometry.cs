using System;

namespace YentsaiDev.WaferMap;

/// <summary>
/// The physical dimensions of a wafer and its dies. Immutable.
/// </summary>
public sealed class WaferGeometry
{
    /// <summary>Initializes a new instance of the <see cref="WaferGeometry"/> class.</summary>
    /// <param name="diameterMm">The wafer diameter, such as 200 or 300.</param>
    /// <param name="dieWidthMm">The die width, excluding the street.</param>
    /// <param name="dieHeightMm">The die height, excluding the street.</param>
    /// <param name="streetWidthMm">The width of the scribe street between dies.</param>
    /// <param name="edgeExclusionMm">The ring at the wafer edge where no good die is expected.</param>
    /// <param name="orientationMark">The kind of orientation mark.</param>
    /// <param name="orientationMarkPosition">Where the orientation mark sits in the unrotated view.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is not a finite number, a size is not positive, or the edge exclusion leaves no usable area.</exception>
    public WaferGeometry(
        double diameterMm,
        double dieWidthMm,
        double dieHeightMm,
        double streetWidthMm = 0,
        double edgeExclusionMm = 0,
        OrientationMark orientationMark = OrientationMark.Notch,
        OrientationMarkPosition orientationMarkPosition = OrientationMarkPosition.Bottom)
    {
        RequirePositive(diameterMm, nameof(diameterMm));
        RequirePositive(dieWidthMm, nameof(dieWidthMm));
        RequirePositive(dieHeightMm, nameof(dieHeightMm));
        RequireNonNegative(streetWidthMm, nameof(streetWidthMm));
        RequireNonNegative(edgeExclusionMm, nameof(edgeExclusionMm));
        if (edgeExclusionMm >= diameterMm / 2)
        {
            throw new ArgumentOutOfRangeException(nameof(edgeExclusionMm), edgeExclusionMm, "Edge exclusion must be less than the wafer radius.");
        }

        DiameterMm = diameterMm;
        DieWidthMm = dieWidthMm;
        DieHeightMm = dieHeightMm;
        StreetWidthMm = streetWidthMm;
        EdgeExclusionMm = edgeExclusionMm;
        OrientationMark = orientationMark;
        OrientationMarkPosition = orientationMarkPosition;
    }

    /// <summary>Gets the wafer diameter.</summary>
    public double DiameterMm { get; }

    /// <summary>Gets the die width, excluding the street.</summary>
    public double DieWidthMm { get; }

    /// <summary>Gets the die height, excluding the street.</summary>
    public double DieHeightMm { get; }

    /// <summary>Gets the width of the scribe street between dies.</summary>
    public double StreetWidthMm { get; }

    /// <summary>Gets the ring at the wafer edge where no good die is expected.</summary>
    public double EdgeExclusionMm { get; }

    /// <summary>Gets the kind of orientation mark.</summary>
    public OrientationMark OrientationMark { get; }

    /// <summary>Gets where the orientation mark sits in the unrotated view.</summary>
    public OrientationMarkPosition OrientationMarkPosition { get; }

    /// <summary>Gets the distance between the centers of horizontally adjacent dies.</summary>
    public double PitchXMm => DieWidthMm + StreetWidthMm;

    /// <summary>Gets the distance between the centers of vertically adjacent dies.</summary>
    public double PitchYMm => DieHeightMm + StreetWidthMm;

    /// <summary>Gets the radius of the area inside the edge exclusion.</summary>
    public double EffectiveRadiusMm => (DiameterMm / 2) - EdgeExclusionMm;

    private static void RequirePositive(double value, string name)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "Value must be a positive finite number.");
        }
    }

    private static void RequireNonNegative(double value, string name)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "Value must be a non-negative finite number.");
        }
    }
}
