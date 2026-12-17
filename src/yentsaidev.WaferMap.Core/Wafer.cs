using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace YentsaiDev.WaferMap;

/// <summary>
/// A wafer: its geometry, its bin table and its dies. Create one with <see cref="WaferBuilder"/>
/// or <see cref="FromJson"/>. Not thread-safe: use it from the UI thread only.
/// </summary>
public sealed class Wafer
{
    private readonly List<Die> _dies;
    private readonly Dictionary<DieCoordinate, Die> _byCoordinate;

    internal Wafer(WaferGeometry geometry, WaferCoordinateSystem coordinateSystem, BinTable bins, IEnumerable<Die> dies)
    {
        Geometry = geometry;
        CoordinateSystem = coordinateSystem;
        Bins = bins;
        _dies = [];
        _byCoordinate = [];
        foreach (Die die in dies)
        {
            if (_byCoordinate.ContainsKey(die.Coordinate))
            {
                throw new ArgumentException($"Duplicate die at {die.Coordinate}.", nameof(dies));
            }

            RequireKnownBin(die.OriginalBin, nameof(dies));
            RequireKnownBin(die.CurrentBin, nameof(dies));
            _byCoordinate.Add(die.Coordinate, die);
            _dies.Add(die);
        }

        History = new WaferHistory(this);
    }

    /// <summary>
    /// Occurs after dies change. One event covers a whole edit, undo, redo or lock change.
    /// </summary>
    public event EventHandler<DiesChangedEventArgs>? DiesChanged;

    /// <summary>Gets the physical dimensions.</summary>
    public WaferGeometry Geometry { get; }

    /// <summary>Gets how die coordinates map to physical positions.</summary>
    public WaferCoordinateSystem CoordinateSystem { get; }

    /// <summary>Gets the bins dies can be marked with.</summary>
    public BinTable Bins { get; }

    /// <summary>Gets all dies.</summary>
    public IReadOnlyList<Die> Dies => _dies;

    /// <summary>Gets the undo and redo history of bin edits.</summary>
    public WaferHistory History { get; }

    /// <summary>Reads a wafer written by <see cref="ToJson"/>.</summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The wafer, with an empty history.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The text is not a valid wafer document.</exception>
    /// <exception cref="NotSupportedException">The document was written by a newer version of this library.</exception>
    public static Wafer FromJson(string json) => WaferJson.Read(json);

    /// <summary>Gets the die at the given coordinate.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The die.</returns>
    /// <exception cref="KeyNotFoundException">No die exists at this coordinate.</exception>
    public Die GetDie(int x, int y) => TryGetDie(x, y, out Die? die)
        ? die
        : throw new KeyNotFoundException($"No die at {new DieCoordinate(x, y)}.");

    /// <summary>Tries to get the die at the given coordinate.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="die">The die, or <see langword="null"/> when none exists there.</param>
    /// <returns><see langword="true"/> when a die exists at this coordinate.</returns>
    public bool TryGetDie(int x, int y, [NotNullWhen(true)] out Die? die) =>
        _byCoordinate.TryGetValue(new DieCoordinate(x, y), out die);

    /// <summary>Gets the physical center of the die at the given coordinate. The die does not need to exist.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The center, relative to the wafer center.</returns>
    public PointMm GetDieCenterMm(int x, int y)
    {
        WaferCoordinateSystem cs = CoordinateSystem;
        return new PointMm(
            cs.ReferenceCenterMm.X + ((x - cs.ReferenceDie.X) * Geometry.PitchXMm * cs.SignX),
            cs.ReferenceCenterMm.Y + ((y - cs.ReferenceDie.Y) * Geometry.PitchYMm * cs.SignY));
    }

    /// <summary>Finds the die under a physical point. Points in the street between dies hit nothing.</summary>
    /// <param name="point">The point, relative to the wafer center.</param>
    /// <param name="die">The die, or <see langword="null"/> when the point hits none.</param>
    /// <returns><see langword="true"/> when the point is on a die.</returns>
    public bool TryGetDieAt(PointMm point, [NotNullWhen(true)] out Die? die)
    {
        die = null;
        WaferCoordinateSystem cs = CoordinateSystem;
        double fx = cs.ReferenceDie.X + ((point.X - cs.ReferenceCenterMm.X) / (Geometry.PitchXMm * cs.SignX));
        double fy = cs.ReferenceDie.Y + ((point.Y - cs.ReferenceCenterMm.Y) / (Geometry.PitchYMm * cs.SignY));
        if (double.IsNaN(fx) || double.IsNaN(fy) || Math.Abs(fx) > int.MaxValue || Math.Abs(fy) > int.MaxValue)
        {
            return false;
        }

        int x = (int)Math.Round(fx, MidpointRounding.AwayFromZero);
        int y = (int)Math.Round(fy, MidpointRounding.AwayFromZero);
        bool insideX = Math.Abs(fx - x) * Geometry.PitchXMm <= Geometry.DieWidthMm / 2;
        bool insideY = Math.Abs(fy - y) * Geometry.PitchYMm <= Geometry.DieHeightMm / 2;
        return insideX && insideY && TryGetDie(x, y, out die);
    }

    /// <summary>Sets the bin of one die, as one undoable step.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="binCode">The bin code, or <see langword="null"/> to clear the mark.</param>
    /// <returns><see langword="true"/> when the bin changed; <see langword="false"/> when the die is locked or already has this bin.</returns>
    /// <exception cref="KeyNotFoundException">No die exists at this coordinate.</exception>
    /// <exception cref="ArgumentException"><paramref name="binCode"/> is not in <see cref="Bins"/>.</exception>
    public bool SetBin(int x, int y, int? binCode) => SetBins([new DieCoordinate(x, y)], binCode) == 1;

    /// <summary>Sets the bin of several dies, as one undoable step and one <see cref="DiesChanged"/> event.</summary>
    /// <param name="coordinates">The dies to change.</param>
    /// <param name="binCode">The bin code, or <see langword="null"/> to clear the mark.</param>
    /// <returns>How many dies changed. Locked dies and dies that already have this bin are skipped.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="coordinates"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">A coordinate has no die. Nothing is changed.</exception>
    /// <exception cref="ArgumentException"><paramref name="binCode"/> is not in <see cref="Bins"/>.</exception>
    public int SetBins(IEnumerable<DieCoordinate> coordinates, int? binCode)
    {
        if (coordinates is null)
        {
            throw new ArgumentNullException(nameof(coordinates));
        }

        RequireKnownBin(binCode, nameof(binCode));

        var targets = new List<Die>();
        var seen = new HashSet<DieCoordinate>();
        foreach (DieCoordinate c in coordinates)
        {
            Die die = GetDie(c.X, c.Y);
            if (seen.Add(c) && !die.IsLocked && die.CurrentBin != binCode)
            {
                targets.Add(die);
            }
        }

        if (targets.Count == 0)
        {
            return 0;
        }

        var edit = new BinEdit(targets, binCode);
        ApplyBins(edit.Dies, edit.NewBins, DieChangeReason.Edit);
        History.Push(edit);
        return targets.Count;
    }

    /// <summary>
    /// Locks or unlocks a die. Locked dies ignore <see cref="SetBin(int, int, int?)"/>, undo and redo.
    /// Locking is not recorded in the history.
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="locked">Whether to lock the die.</param>
    /// <exception cref="KeyNotFoundException">No die exists at this coordinate.</exception>
    public void SetLocked(int x, int y, bool locked)
    {
        Die die = GetDie(x, y);
        if (die.IsLocked == locked)
        {
            return;
        }

        die.IsLocked = locked;
        DiesChanged?.Invoke(this, new DiesChangedEventArgs(DieChangeReason.Lock, [new DieChange(die, die.CurrentBin, die.CurrentBin)]));
    }

    /// <summary>Counts dies per bin. Runs in time proportional to the number of dies.</summary>
    /// <param name="includeEdgeDies">Whether edge dies are counted.</param>
    /// <returns>The summary.</returns>
    public BinSummary GetBinSummary(bool includeEdgeDies = true) => BinSummary.Compute(this, includeEdgeDies);

    /// <summary>Writes the wafer, including original and current bins, to JSON. View state such as rotation is not saved.</summary>
    /// <param name="indented">Whether to indent the output for reading.</param>
    /// <returns>The JSON text.</returns>
    public string ToJson(bool indented = false) => WaferJson.Write(this, indented);

    /// <summary>
    /// Sets bins without recording history, skipping locked dies, and raises one event for what changed.
    /// </summary>
    internal void ApplyBins(IReadOnlyList<Die> dies, IReadOnlyList<int?> bins, DieChangeReason reason)
    {
        var changes = new List<DieChange>(dies.Count);
        for (int i = 0; i < dies.Count; i++)
        {
            Die die = dies[i];
            if (die.IsLocked || die.CurrentBin == bins[i])
            {
                continue;
            }

            changes.Add(new DieChange(die, die.CurrentBin, bins[i]));
            die.CurrentBin = bins[i];
        }

        if (changes.Count > 0)
        {
            DiesChanged?.Invoke(this, new DiesChangedEventArgs(reason, changes));
        }
    }

    private void RequireKnownBin(int? binCode, string paramName)
    {
        if (binCode is int code && !Bins.Contains(code))
        {
            throw new ArgumentException($"Bin code {code} is not in the bin table.", paramName);
        }
    }
}
