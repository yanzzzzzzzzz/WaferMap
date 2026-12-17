namespace YentsaiDev.WaferMap.Tests;

public class JsonTests
{
    [Fact]
    public void RoundTrip_KeepsEverything()
    {
        var geometry = new WaferGeometry(10, 2, 2, 0.1, 0.5, OrientationMark.Flat, OrientationMarkPosition.Left);
        var options = new WaferGenerationOptions { Origin = OriginLocation.Center, XAxis = XAxisDirection.Left, YAxis = YAxisDirection.Up };
        Wafer original = WaferBuilder.FromGeometry(geometry, TestData.Bins, options);
        original.SetBin(0, 0, TestData.Ng);
        original.SetBin(1, 0, TestData.Ink);
        original.SetLocked(1, 1, true);

        var copy = Wafer.FromJson(original.ToJson());

        Assert.Equal(geometry.DiameterMm, copy.Geometry.DiameterMm);
        Assert.Equal(geometry.StreetWidthMm, copy.Geometry.StreetWidthMm);
        Assert.Equal(geometry.EdgeExclusionMm, copy.Geometry.EdgeExclusionMm);
        Assert.Equal(OrientationMark.Flat, copy.Geometry.OrientationMark);
        Assert.Equal(OrientationMarkPosition.Left, copy.Geometry.OrientationMarkPosition);
        Assert.Equal(original.CoordinateSystem.ReferenceDie, copy.CoordinateSystem.ReferenceDie);
        Assert.Equal(original.CoordinateSystem.ReferenceCenterMm, copy.CoordinateSystem.ReferenceCenterMm);
        Assert.Equal(XAxisDirection.Left, copy.CoordinateSystem.XAxis);
        Assert.Equal(YAxisDirection.Up, copy.CoordinateSystem.YAxis);
        Assert.Equal(TestData.Bins.Select(b => (b.Code, b.Name, b.Color, b.IsPass)), copy.Bins.Select(b => (b.Code, b.Name, b.Color, b.IsPass)));
        Assert.Equal(
            original.Dies.Select(d => (d.Coordinate, d.OriginalBin, d.CurrentBin, d.IsEdge, d.IsLocked)),
            copy.Dies.Select(d => (d.Coordinate, d.OriginalBin, d.CurrentBin, d.IsEdge, d.IsLocked)));
        Assert.False(copy.History.CanUndo);
    }

    [Fact]
    public void RoundTrip_OriginalAndClearedCurrentBin()
    {
        DieDefinition[] dies = [new(0, 0) { OriginalBin = TestData.Ok, CurrentBin = null }];
        Wafer wafer = WaferBuilder.FromDies(TestData.SmallGeometry, TestData.Bins, dies);

        Die die = Wafer.FromJson(wafer.ToJson()).GetDie(0, 0);

        Assert.Equal(TestData.Ok, die.OriginalBin);
        Assert.Null(die.CurrentBin);
    }

    [Fact]
    public void ToJson_OmitsDefaultDieFields()
    {
        string json = TestData.SmallWafer().ToJson();

        Assert.Contains("\"formatVersion\":1", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"locked\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"orig\"", json, StringComparison.Ordinal);
        Assert.Contains("\"xAxis\":\"Right\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void FromJson_NewerVersion_ThrowsNotSupportedException()
    {
        string json = TestData.SmallWafer().ToJson().Replace("\"formatVersion\":1", "\"formatVersion\":2", StringComparison.Ordinal);

        Assert.Throws<NotSupportedException>(() => Wafer.FromJson(json));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"formatVersion\":0}")]
    [InlineData("{\"formatVersion\":1}")]
    [InlineData("{\"formatVersion\":1,\"geometry\":null,\"coordinateSystem\":null,\"bins\":[],\"dies\":[]}")]
    public void FromJson_Invalid_ThrowsFormatException(string json)
    {
        Assert.Throws<FormatException>(() => Wafer.FromJson(json));
    }

    [Theory]
    [InlineData("\"dies\":[", "\"dies\":[{\"x\":0,\"y\":0},")]
    [InlineData("\"dies\":[", "\"dies\":[{\"x\":99,\"y\":99,\"cur\":42},")]
    [InlineData("\"#2ECC71\"", "\"green\"")]
    [InlineData("\"diameterMm\":10", "\"diameterMm\":-10")]
    [InlineData("\"xAxis\":\"Right\"", "\"xAxis\":\"Sideways\"")]
    public void FromJson_InvalidData_ThrowsFormatException(string find, string replace)
    {
        string json = TestData.SmallWafer().ToJson().Replace(find, replace, StringComparison.Ordinal);

        Assert.Throws<FormatException>(() => Wafer.FromJson(json));
    }
}
