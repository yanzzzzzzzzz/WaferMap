namespace YentsaiDev.WaferMap.Tests;

public class HitTestTests
{
    public static TheoryData<OriginLocation, XAxisDirection, YAxisDirection> Layouts()
    {
        var data = new TheoryData<OriginLocation, XAxisDirection, YAxisDirection>();
        foreach (OriginLocation origin in Enum.GetValues<OriginLocation>())
        {
            foreach (XAxisDirection x in Enum.GetValues<XAxisDirection>())
            {
                foreach (YAxisDirection y in Enum.GetValues<YAxisDirection>())
                {
                    data.Add(origin, x, y);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void TryGetDieAt_EveryDieCenterAndInnerCorner_HitsThatDie(OriginLocation origin, XAxisDirection x, YAxisDirection y)
    {
        var geometry = new WaferGeometry(50, 3, 2, streetWidthMm: 0.2);
        var options = new WaferGenerationOptions { Origin = origin, XAxis = x, YAxis = y, GridOffsetXMm = 0.7 };
        Wafer wafer = WaferBuilder.FromGeometry(geometry, TestData.Bins, options);

        foreach (Die die in wafer.Dies)
        {
            PointMm c = wafer.GetDieCenterMm(die.X, die.Y);
            Assert.True(wafer.TryGetDieAt(c, out Die? hit));
            Assert.Same(die, hit);
            Assert.True(wafer.TryGetDieAt(new PointMm(c.X + 1.49, c.Y - 0.99), out hit));
            Assert.Same(die, hit);
        }
    }

    [Fact]
    public void TryGetDieAt_Street_HitsNothing()
    {
        var geometry = new WaferGeometry(50, 2, 2, streetWidthMm: 0.4);
        Wafer wafer = WaferBuilder.FromGeometry(geometry, TestData.Bins);
        PointMm c = wafer.GetDieCenterMm(5, 5);

        Assert.False(wafer.TryGetDieAt(new PointMm(c.X + 1.2, c.Y), out _));
        Assert.False(wafer.TryGetDieAt(new PointMm(c.X, c.Y - 1.2), out _));
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(1e300, 0)]
    [InlineData(double.NaN, 0)]
    public void TryGetDieAt_OutsideWafer_HitsNothing(double x, double y)
    {
        Wafer wafer = TestData.SmallWafer();

        Assert.False(wafer.TryGetDieAt(new PointMm(x, y), out Die? die));
        Assert.Null(die);
    }
}
