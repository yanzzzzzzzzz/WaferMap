namespace YentsaiDev.WaferMap.Tests;

public class HistoryTests
{
    private readonly Wafer _wafer = TestData.SmallWafer();

    [Fact]
    public void UndoRedo_RestoresBinsAndReportsReason()
    {
        var reasons = new List<DieChangeReason>();
        _wafer.SetBin(2, 2, TestData.Ok);
        _wafer.SetBin(2, 2, TestData.Ng);
        _wafer.DiesChanged += (_, e) => reasons.Add(e.Reason);

        Assert.True(_wafer.History.Undo());
        Assert.Equal(TestData.Ok, _wafer.GetDie(2, 2).CurrentBin);
        Assert.True(_wafer.History.Undo());
        Assert.Null(_wafer.GetDie(2, 2).CurrentBin);
        Assert.False(_wafer.GetDie(2, 2).IsModified);
        Assert.False(_wafer.History.Undo());

        Assert.True(_wafer.History.Redo());
        Assert.Equal(TestData.Ok, _wafer.GetDie(2, 2).CurrentBin);
        Assert.Equal([DieChangeReason.Undo, DieChangeReason.Undo, DieChangeReason.Redo], reasons);
    }

    [Fact]
    public void NewEdit_ClearsRedo()
    {
        _wafer.SetBin(2, 2, TestData.Ok);
        _wafer.History.Undo();

        _wafer.SetBin(1, 1, TestData.Ng);

        Assert.False(_wafer.History.CanRedo);
    }

    [Fact]
    public void MaxDepth_DropsOldestEdits()
    {
        _wafer.History.MaxDepth = 2;
        _wafer.SetBin(1, 1, TestData.Ok);
        _wafer.SetBin(2, 2, TestData.Ok);
        _wafer.SetBin(3, 3, TestData.Ok);

        Assert.Equal(2, _wafer.History.UndoCount);
        _wafer.History.Undo();
        _wafer.History.Undo();
        Assert.Equal(TestData.Ok, _wafer.GetDie(1, 1).CurrentBin);
    }

    [Fact]
    public void MaxDepth_Zero_TurnsHistoryOff()
    {
        _wafer.History.MaxDepth = 0;

        _wafer.SetBin(1, 1, TestData.Ok);

        Assert.False(_wafer.History.CanUndo);
    }

    [Fact]
    public void MaxDepth_Negative_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _wafer.History.MaxDepth = -1);
    }

    [Fact]
    public void Undo_SkipsDiesLockedSinceTheEdit()
    {
        _wafer.SetBins([new(1, 1), new(2, 2)], TestData.Ng);
        _wafer.SetLocked(2, 2, true);

        _wafer.History.Undo();

        Assert.Null(_wafer.GetDie(1, 1).CurrentBin);
        Assert.Equal(TestData.Ng, _wafer.GetDie(2, 2).CurrentBin);
    }

    [Fact]
    public void Changed_RaisedOnPushUndoRedoAndClear()
    {
        int raised = 0;
        _wafer.History.Changed += (_, _) => raised++;

        _wafer.SetBin(1, 1, TestData.Ok);
        _wafer.History.Undo();
        _wafer.History.Redo();
        _wafer.History.Clear();
        _wafer.History.Clear();

        Assert.Equal(4, raised);
        Assert.False(_wafer.History.CanUndo);
        Assert.Equal(TestData.Ok, _wafer.GetDie(1, 1).CurrentBin);
    }
}
