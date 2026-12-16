using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace YentsaiDev.WaferMap;

/// <summary>
/// The immutable, ordered set of bins a wafer can use. Bin codes are unique.
/// The order is the display order in palettes and legends.
/// </summary>
public sealed class BinTable : IReadOnlyList<Bin>
{
    private readonly Bin[] _bins;
    private readonly Dictionary<int, Bin> _byCode;

    /// <summary>Initializes a new instance of the <see cref="BinTable"/> class, keeping the order of <paramref name="bins"/>.</summary>
    /// <param name="bins">The bins.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bins"/> or one of its items is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Two bins share the same code.</exception>
    public BinTable(IEnumerable<Bin> bins)
    {
        if (bins is null)
        {
            throw new ArgumentNullException(nameof(bins));
        }

        var list = new List<Bin>();
        _byCode = [];
        foreach (Bin bin in bins)
        {
            if (bin is null)
            {
                throw new ArgumentNullException(nameof(bins), "Bin table must not contain null.");
            }

            if (_byCode.ContainsKey(bin.Code))
            {
                throw new ArgumentException($"Duplicate bin code {bin.Code}.", nameof(bins));
            }

            _byCode.Add(bin.Code, bin);
            list.Add(bin);
        }

        _bins = list.ToArray();
    }

    /// <inheritdoc/>
    public int Count => _bins.Length;

    /// <summary>Gets the bin at the given display position. To look up by code, use <see cref="GetByCode"/>.</summary>
    /// <param name="index">The zero-based display position.</param>
    public Bin this[int index] => _bins[index];

    /// <summary>Determines whether a bin with the given code exists.</summary>
    /// <param name="code">The bin code.</param>
    /// <returns><see langword="true"/> when the code exists.</returns>
    public bool Contains(int code) => _byCode.ContainsKey(code);

    /// <summary>Gets the bin with the given code.</summary>
    /// <param name="code">The bin code.</param>
    /// <returns>The bin.</returns>
    /// <exception cref="KeyNotFoundException">No bin has this code.</exception>
    public Bin GetByCode(int code) => TryGetByCode(code, out Bin? bin)
        ? bin
        : throw new KeyNotFoundException($"Bin code {code} is not in the table.");

    /// <summary>Tries to get the bin with the given code.</summary>
    /// <param name="code">The bin code.</param>
    /// <param name="bin">The bin, or <see langword="null"/> when not found.</param>
    /// <returns><see langword="true"/> when the code exists.</returns>
    public bool TryGetByCode(int code, [NotNullWhen(true)] out Bin? bin) => _byCode.TryGetValue(code, out bin);

    /// <inheritdoc/>
    public IEnumerator<Bin> GetEnumerator() => ((IEnumerable<Bin>)_bins).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
