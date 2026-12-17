namespace YentsaiDev.WaferMap.Tests;

public class BinSummaryTests
{
    [Fact]
    public void GetBinSummary_BlankWafer_HasNoYield()
    {
        BinSummary s = TestData.SmallWafer().GetBinSummary();

        Assert.Equal(25, s.Total);
        Assert.Equal(0, s.Tested);
        Assert.Equal(25, s.Untested);
        Assert.Null(s.Yield);
        Assert.Equal(3, s.Items.Count);
        Assert.All(s.Items, i => Assert.Equal(0, i.Ratio));
    }

    [Fact]
    public void GetBinSummary_CountsBinsAndYield()
    {
        Wafer wafer = TestData.SmallWafer();
        wafer.SetBins([new(1, 1), new(2, 2), new(3, 3)], TestData.Ok);
        wafer.SetBin(1, 2, TestData.Ng);

        BinSummary s = wafer.GetBinSummary();

        Assert.Equal(4, s.Tested);
        Assert.Equal(3, s.PassCount);
        Assert.Equal(1, s.FailCount);
        Assert.Equal(0.75, s.Yield);
        Assert.Equal(4, s.ModifiedCount);
        BinSummaryItem ok = s.Items[0];
        Assert.Equal(TestData.Ok, ok.Bin.Code);
        Assert.Equal(3, ok.Count);
        Assert.Equal(0.75, ok.Ratio);
    }

    [Fact]
    public void GetBinSummary_ExcludingEdgeDies_CountsOnlyWholeDies()
    {
        Wafer wafer = TestData.SmallWafer();
        wafer.SetBin(0, 0, TestData.Ng);
        wafer.SetBin(2, 2, TestData.Ok);

        BinSummary s = wafer.GetBinSummary(includeEdgeDies: false);

        Assert.Equal(9, s.Total);
        Assert.Equal(1.0, s.Yield);
    }
}
