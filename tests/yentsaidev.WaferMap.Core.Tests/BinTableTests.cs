namespace YentsaiDev.WaferMap.Tests;

public class BinTableTests
{
    private static readonly WaferColor Green = WaferColor.FromHex("#2ECC71");
    private static readonly WaferColor Red = WaferColor.FromHex("#E74C3C");

    [Fact]
    public void Constructor_KeepsDisplayOrder()
    {
        var table = new BinTable([new Bin(9, "NG", Red, false), new Bin(1, "OK", Green, true)]);

        Assert.Equal(2, table.Count);
        Assert.Equal(9, table[0].Code);
        Assert.Equal(1, table[1].Code);
    }

    [Fact]
    public void Constructor_DuplicateCode_ThrowsArgumentException()
    {
        Bin[] bins = [new Bin(1, "OK", Green, true), new Bin(1, "Also OK", Green, true)];

        Assert.Throws<ArgumentException>(() => new BinTable(bins));
    }

    [Fact]
    public void Constructor_NullItem_ThrowsArgumentNullException()
    {
        Bin[] bins = [new Bin(1, "OK", Green, true), null!];

        Assert.Throws<ArgumentNullException>(() => new BinTable(bins));
    }

    [Fact]
    public void GetByCode_ExistingCode_ReturnsBin()
    {
        var table = new BinTable([new Bin(1, "OK", Green, true), new Bin(2, "NG", Red, false)]);

        Assert.Equal("NG", table.GetByCode(2).Name);
        Assert.True(table.Contains(2));
    }

    [Fact]
    public void GetByCode_MissingCode_ThrowsKeyNotFoundException()
    {
        var table = new BinTable([new Bin(1, "OK", Green, true)]);

        Assert.Throws<KeyNotFoundException>(() => table.GetByCode(42));
        Assert.False(table.TryGetByCode(42, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Bin_BlankName_ThrowsArgumentException(string name)
    {
        Assert.Throws<ArgumentException>(() => new Bin(1, name, Green, true));
    }
}
