using System.Collections.Generic;

namespace YentsaiDev.WaferMap;

/// <summary>
/// Die counts per bin and the yield, at the moment <see cref="Wafer.GetBinSummary"/> was called.
/// </summary>
public sealed class BinSummary
{
    private BinSummary(int total, int tested, int passCount, int modifiedCount, IReadOnlyList<BinSummaryItem> items)
    {
        Total = total;
        Tested = tested;
        PassCount = passCount;
        ModifiedCount = modifiedCount;
        Items = items;
    }

    /// <summary>Gets the number of dies counted.</summary>
    public int Total { get; }

    /// <summary>Gets the number of dies that have a bin.</summary>
    public int Tested { get; }

    /// <summary>Gets the number of dies without a bin.</summary>
    public int Untested => Total - Tested;

    /// <summary>Gets the number of dies in a passing bin.</summary>
    public int PassCount { get; }

    /// <summary>Gets the number of dies in a failing bin.</summary>
    public int FailCount => Tested - PassCount;

    /// <summary>Gets the number of dies whose bin differs from the original.</summary>
    public int ModifiedCount { get; }

    /// <summary>Gets <see cref="PassCount"/> divided by <see cref="Tested"/>, from 0 to 1; <see langword="null"/> when nothing is tested.</summary>
    public double? Yield => Tested == 0 ? null : (double)PassCount / Tested;

    /// <summary>Gets one entry per bin, in <see cref="BinTable"/> order, including bins with no dies.</summary>
    public IReadOnlyList<BinSummaryItem> Items { get; }

    internal static BinSummary Compute(Wafer wafer, bool includeEdgeDies)
    {
        var counts = new Dictionary<int, int>();
        int total = 0;
        int tested = 0;
        int modified = 0;
        foreach (Die die in wafer.Dies)
        {
            if (die.IsEdge && !includeEdgeDies)
            {
                continue;
            }

            total++;
            if (die.IsModified)
            {
                modified++;
            }

            if (die.CurrentBin is int code)
            {
                tested++;
                counts.TryGetValue(code, out int count);
                counts[code] = count + 1;
            }
        }

        var items = new List<BinSummaryItem>(wafer.Bins.Count);
        int pass = 0;
        foreach (Bin bin in wafer.Bins)
        {
            counts.TryGetValue(bin.Code, out int count);
            if (bin.IsPass)
            {
                pass += count;
            }

            items.Add(new BinSummaryItem(bin, count, tested == 0 ? 0 : (double)count / tested));
        }

        return new BinSummary(total, tested, pass, modified, items);
    }
}
