namespace YentsaiDev.WaferMap.Tests;

public class WaferColorTests
{
    [Theory]
    [InlineData("#2ECC71", 0x2E, 0xCC, 0x71, 0xFF)]
    [InlineData("2ecc71", 0x2E, 0xCC, 0x71, 0xFF)]
    [InlineData("#802ECC71", 0x2E, 0xCC, 0x71, 0x80)]
    public void FromHex_ValidText_ParsesComponents(string hex, byte r, byte g, byte b, byte a)
    {
        var color = WaferColor.FromHex(hex);

        Assert.Equal(new WaferColor(r, g, b, a), color);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("#+12345")]
    public void FromHex_InvalidText_ThrowsFormatException(string hex)
    {
        Assert.Throws<FormatException>(() => WaferColor.FromHex(hex));
    }

    [Fact]
    public void FromHex_Null_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => WaferColor.FromHex(null!));
    }

    [Fact]
    public void TryFromHex_Null_ReturnsFalse()
    {
        Assert.False(WaferColor.TryFromHex(null, out _));
    }

    [Theory]
    [InlineData("#2ECC71")]
    [InlineData("#802ECC71")]
    public void ToHex_RoundTripsThroughFromHex(string hex)
    {
        Assert.Equal(hex, WaferColor.FromHex(hex).ToHex());
    }

    [Fact]
    public void Equality_SameComponents_AreEqualWithSameHashCode()
    {
        var a = new WaferColor(1, 2, 3, 4);
        var b = new WaferColor(1, 2, 3, 4);

        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentAlpha_AreNotEqual()
    {
        Assert.NotEqual(new WaferColor(1, 2, 3, 4), new WaferColor(1, 2, 3, 5));
    }
}
