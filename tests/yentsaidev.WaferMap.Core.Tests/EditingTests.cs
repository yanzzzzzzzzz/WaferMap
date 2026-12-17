namespace YentsaiDev.WaferMap.Tests;

public class EditingTests
{
    private readonly Wafer _wafer = TestData.SmallWafer();
    private readonly List<DiesChangedEventArgs> _events = [];

    public EditingTests()
    {
        _wafer.DiesChanged += (_, e) => _events.Add(e);
    }

    [Fact]
    public void SetBin_ChangesDieAndRaisesOneEvent()
    {
        bool changed = _wafer.SetBin(2, 2, TestData.Ng);

        Assert.True(changed);
        Die die = _wafer.GetDie(2, 2);
        Assert.Equal(TestData.Ng, die.CurrentBin);
        Assert.True(die.IsModified);
        DiesChangedEventArgs e = Assert.Single(_events);
        Assert.Equal(DieChangeReason.Edit, e.Reason);
        DieChange change = Assert.Single(e.Changes);
        Assert.Same(die, change.Die);
        Assert.Null(change.OldBin);
        Assert.Equal(TestData.Ng, change.NewBin);
        Assert.True(_wafer.History.CanUndo);
    }

    [Fact]
    public void SetBin_SameBin_ReturnsFalseWithoutHistory()
    {
        _wafer.SetBin(2, 2, TestData.Ok);

        Assert.False(_wafer.SetBin(2, 2, TestData.Ok));
        Assert.Equal(1, _wafer.History.UndoCount);
        Assert.Single(_events);
    }

    [Fact]
    public void SetBin_LockedDie_ReturnsFalse()
    {
        _wafer.SetLocked(2, 2, true);

        Assert.False(_wafer.SetBin(2, 2, TestData.Ng));
        Assert.Null(_wafer.GetDie(2, 2).CurrentBin);
    }

    [Fact]
    public void SetBin_UnknownBin_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _wafer.SetBin(2, 2, 42));
    }

    [Fact]
    public void SetBin_MissingDie_ThrowsKeyNotFoundException()
    {
        Assert.Throws<KeyNotFoundException>(() => _wafer.SetBin(99, 99, TestData.Ok));
    }

    [Fact]
    public void SetBin_Null_ClearsMark()
    {
        _wafer.SetBin(2, 2, TestData.Ng);

        Assert.True(_wafer.SetBin(2, 2, null));
        Assert.Null(_wafer.GetDie(2, 2).CurrentBin);
    }

    [Fact]
    public void SetBins_IsOneStepAndOneEvent()
    {
        int count = _wafer.SetBins([new(1, 1), new(2, 2), new(2, 2), new(3, 3)], TestData.Ng);

        Assert.Equal(3, count);
        Assert.Equal(3, Assert.Single(_events).Changes.Count);
        Assert.Equal(1, _wafer.History.UndoCount);

        _wafer.History.Undo();

        Assert.All(_wafer.Dies, d => Assert.Null(d.CurrentBin));
    }

    [Fact]
    public void SetBins_MissingDie_ChangesNothing()
    {
        Assert.Throws<KeyNotFoundException>(() => _wafer.SetBins([new(1, 1), new(99, 99)], TestData.Ng));

        Assert.Null(_wafer.GetDie(1, 1).CurrentBin);
        Assert.Empty(_events);
    }

    [Fact]
    public void SetLocked_RaisesLockEvent()
    {
        _wafer.SetLocked(2, 2, true);
        _wafer.SetLocked(2, 2, true);

        Assert.True(_wafer.GetDie(2, 2).IsLocked);
        Assert.Equal(DieChangeReason.Lock, Assert.Single(_events).Reason);
        Assert.False(_wafer.History.CanUndo);
    }
}
