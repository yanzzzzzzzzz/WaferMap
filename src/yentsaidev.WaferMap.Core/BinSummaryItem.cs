namespace YentsaiDev.WaferMap;

/// <summary>The die count of one bin in a <see cref="BinSummary"/>.</summary>
public sealed class BinSummaryItem
{
    internal BinSummaryItem(Bin bin, int count, double ratio)
    {
        Bin = bin;
        Count = count;
        Ratio = ratio;
    }

    /// <summary>Gets the bin.</summary>
    public Bin Bin { get; }

    /// <summary>Gets the number of dies in this bin.</summary>
    public int Count { get; }

    /// <summary>Gets <see cref="Count"/> divided by the number of tested dies, from 0 to 1.</summary>
    public double Ratio { get; }
}
