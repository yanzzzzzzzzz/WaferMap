namespace YentsaiDev.WaferMap.Tests;

public class WaferBuilderTests
{
    [Fact]
    public void FromGeometry_SmallWafer_GeneratesGridWithEdgeDies()
    {
        Wafer wafer = TestData.SmallWafer();

        Assert.Equal(25, wafer.Dies.Count);
        Assert.Equal(16, wafer.Dies.Count(d => d.IsEdge));
        Assert.All(wafer.Dies, d => Assert.Null(d.CurrentBin));
    }

    [Fact]
    public void FromGeometry_TopLeftOrigin_NumbersFromZeroRightAndDown()
    {
        Wafer wafer = TestData.SmallWafer();

        Assert.Equal(0, wafer.Dies.Min(d => d.X));
        Assert.Equal(4, wafer.Dies.Max(d => d.X));
        Assert.Equal(0, wafer.Dies.Min(d => d.Y));
        Assert.Equal(new PointMm(-4, -4), wafer.GetDieCenterMm(0, 0));
        Assert.Equal(new PointMm(4, 4), wafer.GetDieCenterMm(4, 4));
        Assert.False(wafer.GetDie(2, 2).IsEdge);
        Assert.True(wafer.GetDie(0, 0).IsEdge);
    }

    [Theory]
    [InlineData(OriginLocation.TopLeft, XAxisDirection.Right, YAxisDirection.Down, -4, -4)]
    [InlineData(OriginLocation.TopRight, XAxisDirection.Left, YAxisDirection.Down, 4, -4)]
    [InlineData(OriginLocation.BottomLeft, XAxisDirection.Right, YAxisDirection.Up, -4, 4)]
    [InlineData(OriginLocation.BottomRight, XAxisDirection.Left, YAxisDirection.Up, 4, 4)]
    [InlineData(OriginLocation.Center, XAxisDirection.Right, YAxisDirection.Up, 0, 0)]
    public void FromGeometry_Origin_PutsDieZeroAtExpectedPlace(
        OriginLocation origin, XAxisDirection xAxis, YAxisDirection yAxis, double expectedX, double expectedY)
    {
        Wafer wafer = TestData.SmallWafer(new WaferGenerationOptions { Origin = origin, XAxis = xAxis, YAxis = yAxis });

        Assert.Equal(new PointMm(expectedX, expectedY), wafer.GetDieCenterMm(0, 0));
        Assert.True(wafer.TryGetDie(0, 0, out _));
        Assert.All(wafer.Dies, d => Assert.True(Math.Abs(d.X) <= 4 && Math.Abs(d.Y) <= 4));
    }

    [Fact]
    public void FromGeometry_CenterOriginWithYUp_IncreasingYMovesUp()
    {
        Wafer wafer = TestData.SmallWafer(new WaferGenerationOptions { Origin = OriginLocation.Center, YAxis = YAxisDirection.Up });

        Assert.Equal(new PointMm(0, -2), wafer.GetDieCenterMm(0, 1));
    }

    [Fact]
    public void FromGeometry_EdgeExclusion_RemovesOuterDies()
    {
        var geometry = new WaferGeometry(10, 2, 2, edgeExclusionMm: 2);

        Wafer wafer = WaferBuilder.FromGeometry(geometry, TestData.Bins);

        // Usable radius 3: the 3 × 3 block remains. Only the center die is whole;
        // the side dies reach sqrt(3² + 1²) ≈ 3.16 mm and the corners 4.24 mm.
        Assert.Equal(9, wafer.Dies.Count);
        Assert.Equal(1, wafer.Dies.Count(d => !d.IsEdge));
    }

    [Fact]
    public void FromGeometry_HalfPitchOffset_PutsStreetOnCenter()
    {
        var options = new WaferGenerationOptions { GridOffsetXMm = 1, GridOffsetYMm = 1, Origin = OriginLocation.Center };

        Wafer wafer = WaferBuilder.FromGeometry(TestData.SmallGeometry, TestData.Bins, options);

        Assert.Equal(new PointMm(1, 1), wafer.GetDieCenterMm(0, 0));
        Assert.Equal(wafer.Dies.Count(d => d.X >= 0), wafer.Dies.Count(d => d.X < 0));
    }

    [Fact]
    public void FromGeometry_DieLargerThanWafer_ThrowsArgumentException()
    {
        var geometry = new WaferGeometry(10, 2, 2, streetWidthMm: 20);

        // Pitch 22 mm: only the center die fits.
        Assert.Single(WaferBuilder.FromGeometry(geometry, TestData.Bins).Dies);
        Assert.Throws<ArgumentException>(() => WaferBuilder.FromGeometry(
            geometry, TestData.Bins, new WaferGenerationOptions { GridOffsetXMm = 11, GridOffsetYMm = 11 }));
    }

    [Fact]
    public void FromGeometry_TooManyDies_ThrowsArgumentException()
    {
        var geometry = new WaferGeometry(300, 0.1, 0.1);

        Assert.Throws<ArgumentException>(() => WaferBuilder.FromGeometry(geometry, TestData.Bins));
    }

    [Fact]
    public void FromGeometry_TwoHundredThousandDies_BuildsAndHitTests()
    {
        var geometry = new WaferGeometry(300, 0.6, 0.6);

        Wafer wafer = WaferBuilder.FromGeometry(geometry, TestData.Bins);

        Assert.InRange(wafer.Dies.Count, 190_000, 210_000);
        Die last = wafer.Dies[wafer.Dies.Count - 1];
        Assert.True(wafer.TryGetDieAt(wafer.GetDieCenterMm(last.X, last.Y), out Die? hit));
        Assert.Same(last, hit);
    }

    [Fact]
    public void FromDies_CurrentBinDefaultsToOriginal()
    {
        DieDefinition[] dies =
        [
            new(0, 0) { OriginalBin = TestData.Ok },
            new(1, 0) { OriginalBin = TestData.Ok, CurrentBin = TestData.Ng },
            new(2, 0) { OriginalBin = TestData.Ok, CurrentBin = null },
        ];

        Wafer wafer = WaferBuilder.FromDies(TestData.SmallGeometry, TestData.Bins, dies);

        Assert.Equal(TestData.Ok, wafer.GetDie(0, 0).CurrentBin);
        Assert.False(wafer.GetDie(0, 0).IsModified);
        Assert.Equal(TestData.Ng, wafer.GetDie(1, 0).CurrentBin);
        Assert.True(wafer.GetDie(1, 0).IsModified);
        Assert.Null(wafer.GetDie(2, 0).CurrentBin);
    }

    [Fact]
    public void FromDies_NoCoordinateSystem_CentersBoundingBox()
    {
        DieDefinition[] dies = [new(-5, 10), new(-3, 10), new(-5, 12), new(-3, 12)];

        Wafer wafer = WaferBuilder.FromDies(TestData.SmallGeometry, TestData.Bins, dies);

        Assert.Equal(new PointMm(-2, -2), wafer.GetDieCenterMm(-5, 10));
        Assert.Equal(new PointMm(2, 2), wafer.GetDieCenterMm(-3, 12));
    }

    [Fact]
    public void FromDies_DuplicateCoordinate_ThrowsArgumentException()
    {
        DieDefinition[] dies = [new(0, 0), new(0, 0)];

        Assert.Throws<ArgumentException>(() => WaferBuilder.FromDies(TestData.SmallGeometry, TestData.Bins, dies));
    }

    [Fact]
    public void FromDies_UnknownBin_ThrowsArgumentException()
    {
        DieDefinition[] dies = [new(0, 0) { OriginalBin = 42 }];

        Assert.Throws<ArgumentException>(() => WaferBuilder.FromDies(TestData.SmallGeometry, TestData.Bins, dies));
    }
}
