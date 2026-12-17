using System;
using System.Collections.Generic;

namespace YentsaiDev.WaferMap;

/// <summary>Creates <see cref="Wafer"/> instances.</summary>
public static class WaferBuilder
{
    /// <summary>The largest number of dies a generated wafer may have.</summary>
    public const int MaxDieCount = 1_000_000;

    // Dies that fit within this tolerance of the usable circle count as whole, not edge.
    private const double FitToleranceMm = 1e-9;

    /// <summary>
    /// Generates a blank wafer: every die that overlaps the usable area (inside the edge exclusion).
    /// Dies wholly inside are normal; dies partly inside are marked <see cref="Die.IsEdge"/>.
    /// </summary>
    /// <param name="geometry">The wafer and die dimensions.</param>
    /// <param name="bins">The bins dies can be marked with.</param>
    /// <param name="options">The layout and numbering; <see langword="null"/> uses the defaults.</param>
    /// <returns>A wafer whose dies have no bin.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="geometry"/> or <paramref name="bins"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">No die fits, or more than <see cref="MaxDieCount"/> would be generated.</exception>
    public static Wafer FromGeometry(WaferGeometry geometry, BinTable bins, WaferGenerationOptions? options = null)
    {
        if (geometry is null)
        {
            throw new ArgumentNullException(nameof(geometry));
        }

        if (bins is null)
        {
            throw new ArgumentNullException(nameof(bins));
        }

        options ??= new WaferGenerationOptions();
        double radius = geometry.EffectiveRadiusMm;
        double halfW = geometry.DieWidthMm / 2;
        double halfH = geometry.DieHeightMm / 2;
        double pitchX = geometry.PitchXMm;
        double pitchY = geometry.PitchYMm;
        double offsetX = options.GridOffsetXMm;
        double offsetY = options.GridOffsetYMm;

        int minCol = (int)Math.Ceiling((-radius - halfW - offsetX) / pitchX);
        int maxCol = (int)Math.Floor((radius + halfW - offsetX) / pitchX);
        int minRow = (int)Math.Ceiling((-radius - halfH - offsetY) / pitchY);
        int maxRow = (int)Math.Floor((radius + halfH - offsetY) / pitchY);

        // Grid cells (col, row) with col growing right and row growing down.
        var cells = new List<(int Col, int Row, bool IsEdge)>();
        for (int row = minRow; row <= maxRow; row++)
        {
            double cy = offsetY + (row * pitchY);
            for (int col = minCol; col <= maxCol; col++)
            {
                double cx = offsetX + (col * pitchX);
                double nearX = Math.Max(Math.Abs(cx) - halfW, 0);
                double nearY = Math.Max(Math.Abs(cy) - halfH, 0);
                if ((nearX * nearX) + (nearY * nearY) >= radius * radius)
                {
                    continue;
                }

                double farX = Math.Abs(cx) + halfW;
                double farY = Math.Abs(cy) + halfH;
                bool isEdge = Math.Sqrt((farX * farX) + (farY * farY)) > radius + FitToleranceMm;
                cells.Add((col, row, isEdge));
                if (cells.Count > MaxDieCount)
                {
                    throw new ArgumentException($"The geometry would generate more than {MaxDieCount} dies.", nameof(geometry));
                }
            }
        }

        if (cells.Count == 0)
        {
            throw new ArgumentException("No die fits inside the usable area.", nameof(geometry));
        }

        int usedMinCol = int.MaxValue, usedMaxCol = int.MinValue, usedMinRow = int.MaxValue, usedMaxRow = int.MinValue;
        foreach ((int col, int row, _) in cells)
        {
            usedMinCol = Math.Min(usedMinCol, col);
            usedMaxCol = Math.Max(usedMaxCol, col);
            usedMinRow = Math.Min(usedMinRow, row);
            usedMaxRow = Math.Max(usedMaxRow, row);
        }

        (int originCol, int originRow) = options.Origin switch
        {
            OriginLocation.TopLeft => (usedMinCol, usedMinRow),
            OriginLocation.TopRight => (usedMaxCol, usedMinRow),
            OriginLocation.BottomLeft => (usedMinCol, usedMaxRow),
            OriginLocation.BottomRight => (usedMaxCol, usedMaxRow),
            _ => (0, 0),
        };

        var coordinateSystem = new WaferCoordinateSystem(
            new DieCoordinate(0, 0),
            new PointMm(offsetX + (originCol * pitchX), offsetY + (originRow * pitchY)),
            options.XAxis,
            options.YAxis);
        int signX = coordinateSystem.SignX;
        int signY = coordinateSystem.SignY;

        var dies = new List<Die>(cells.Count);
        foreach ((int col, int row, bool isEdge) in cells)
        {
            var coordinate = new DieCoordinate(signX * (col - originCol), signY * (row - originRow));
            dies.Add(new Die(coordinate, null, null, isEdge, isLocked: false));
        }

        return new Wafer(geometry, coordinateSystem, bins, dies);
    }

    /// <summary>Creates a wafer from a list of dies, for example from equipment output.</summary>
    /// <param name="geometry">The wafer and die dimensions.</param>
    /// <param name="bins">The bins dies can be marked with; every bin used by <paramref name="dies"/> must be in it.</param>
    /// <param name="dies">The dies.</param>
    /// <param name="coordinateSystem">
    /// How die coordinates map to physical positions; <see langword="null"/> centers the dies' bounding box on the wafer,
    /// with X growing right and Y growing down.
    /// </param>
    /// <returns>The wafer.</returns>
    /// <exception cref="ArgumentNullException">An argument or a die is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Two dies share a coordinate, or a die uses a bin that is not in <paramref name="bins"/>.</exception>
    public static Wafer FromDies(WaferGeometry geometry, BinTable bins, IEnumerable<DieDefinition> dies, WaferCoordinateSystem? coordinateSystem = null)
    {
        if (geometry is null)
        {
            throw new ArgumentNullException(nameof(geometry));
        }

        if (bins is null)
        {
            throw new ArgumentNullException(nameof(bins));
        }

        if (dies is null)
        {
            throw new ArgumentNullException(nameof(dies));
        }

        var list = new List<Die>();
        foreach (DieDefinition d in dies)
        {
            if (d is null)
            {
                throw new ArgumentNullException(nameof(dies), "Die list must not contain null.");
            }

            list.Add(new Die(new DieCoordinate(d.X, d.Y), d.OriginalBin, d.CurrentBin, d.IsEdge, d.IsLocked));
        }

        return new Wafer(geometry, coordinateSystem ?? CenteredCoordinateSystem(geometry, list), bins, list);
    }

    private static WaferCoordinateSystem CenteredCoordinateSystem(WaferGeometry geometry, List<Die> dies)
    {
        if (dies.Count == 0)
        {
            return new WaferCoordinateSystem(new DieCoordinate(0, 0), new PointMm(0, 0));
        }

        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (Die die in dies)
        {
            minX = Math.Min(minX, die.X);
            maxX = Math.Max(maxX, die.X);
            minY = Math.Min(minY, die.Y);
            maxY = Math.Max(maxY, die.Y);
        }

        // Put the bounding box center on the wafer center.
        double refX = -((double)maxX - minX) / 2 * geometry.PitchXMm;
        double refY = -((double)maxY - minY) / 2 * geometry.PitchYMm;
        return new WaferCoordinateSystem(new DieCoordinate(minX, minY), new PointMm(refX, refY));
    }
}
