using System.Collections.Generic;

namespace YentsaiDev.WaferMap;

/// <summary>One undoable bin edit: the dies it touched with their bins before and after.</summary>
internal sealed class BinEdit
{
    public BinEdit(IReadOnlyList<Die> dies, int? newBin)
    {
        Dies = dies;
        int?[] oldBins = new int?[dies.Count];
        int?[] newBins = new int?[dies.Count];
        for (int i = 0; i < dies.Count; i++)
        {
            oldBins[i] = dies[i].CurrentBin;
            newBins[i] = newBin;
        }

        OldBins = oldBins;
        NewBins = newBins;
    }

    public IReadOnlyList<Die> Dies { get; }

    public IReadOnlyList<int?> OldBins { get; }

    public IReadOnlyList<int?> NewBins { get; }
}
