namespace YentsaiDev.WaferMap.Tests;

public class WaferGeometryTests
{
    [Fact]
    public void Constructor_ComputesPitchAndEffectiveRadius()
    {
        var g = new WaferGeometry(300, dieWidthMm: 5, dieHeightMm: 4, streetWidthMm: 0.1, edgeExclusionMm: 3);

        Assert.Equal(5.1, g.PitchXMm, 9);
        Assert.Equal(4.1, g.PitchYMm, 9);
        Assert.Equal(147, g.EffectiveRadiusMm, 9);
    }

    [Theory]
    [InlineData(0, 1, 1, 0, 0)]
    [InlineData(300, 0, 1, 0, 0)]
    [InlineData(300, 1, -1, 0, 0)]
    [InlineData(300, 1, 1, -0.1, 0)]
    [InlineData(300, 1, 1, 0, 150)]
    [InlineData(double.NaN, 1, 1, 0, 0)]
    [InlineData(double.PositiveInfinity, 1, 1, 0, 0)]
    public void Constructor_InvalidDimension_Throws(double diameter, double w, double h, double street, double exclusion)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WaferGeometry(diameter, w, h, street, exclusion));
    }

    [Fact]
    public void GenerationOptions_NonFiniteOffset_Throws()
    {
        var options = new WaferGenerationOptions();

        Assert.Throws<ArgumentOutOfRangeException>(() => options.GridOffsetXMm = double.NaN);
    }
}
