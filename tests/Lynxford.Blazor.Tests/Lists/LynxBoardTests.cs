using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class LynxBoardTests : BunitContext
{
    private static readonly LynxOption<int>[] Columns = [new(1, "To do"), new(2, "Doing"), new(3, "Done")];
    private readonly Person[] people = [new(1, "Ann", 1), new(2, "Bob", 2)];
    private readonly List<(string, int)> moved = [];
    private readonly SemaphoreSlim saving = new(0);

    public LynxBoardTests() => Services.AddLynxfordBlazor();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) saving.Dispose();
    }

    [Fact]
    public async Task A_dropped_card_stands_in_its_new_column_while_the_page_saves()
    {
        var board = Board();
        await board.FindAll(".lynx-board__card")[0].DragStartAsync(new());
        Assert.Equal([false, true, false], board.FindAll("section").Select(s => s.HasAttribute("data-takes")));

        var dropping = board.FindAll("section")[1].DropAsync(new());

        Assert.Equal([("Ann", 2)], moved);
        Assert.Equal(["0", "2", "0"], Counts(board));
        saving.Release();
        await dropping;
        // The page gave the same items: the move was refused, and the card is back.
        Assert.Equal(["1", "1", "0"], Counts(board));
    }

    [Fact]
    public async Task A_card_cannot_be_dropped_where_it_may_not_go()
    {
        var board = Board();

        await board.FindAll(".lynx-board__card")[0].DragStartAsync(new());
        await board.FindAll("section")[2].DropAsync(new());

        Assert.Empty(moved);
    }

    private static IEnumerable<string> Counts(IRenderedComponent<LynxBoard<Person, int>> board) =>
        board.FindAll(".lynx-board__count").Select(c => c.TextContent);

    private IRenderedComponent<LynxBoard<Person, int>> Board() => Render<LynxBoard<Person, int>>(p => p
        .Add(x => x.Items, people)
        .Add(x => x.Columns, Columns)
        .Add(x => x.Column, person => person.Age)
        .Add(x => x.CanDrop, (_, to) => to != 3)
        .Add(x => x.OnMoved, async move =>
        {
            moved.Add((move.Item.Name, move.To));
            await saving.WaitAsync();
        })
        .Add(x => x.ChildContent, person => person.Name));
}
