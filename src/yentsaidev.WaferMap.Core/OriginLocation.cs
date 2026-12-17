namespace YentsaiDev.WaferMap;

/// <summary>Which die <see cref="WaferBuilder"/> numbers as (0, 0).</summary>
public enum OriginLocation
{
    /// <summary>The top-left corner of the die grid's bounding box.</summary>
    TopLeft,

    /// <summary>The top-right corner of the die grid's bounding box.</summary>
    TopRight,

    /// <summary>The bottom-left corner of the die grid's bounding box.</summary>
    BottomLeft,

    /// <summary>The bottom-right corner of the die grid's bounding box.</summary>
    BottomRight,

    /// <summary>The die whose center is nearest the grid offset point (the wafer center by default).</summary>
    Center,
}
