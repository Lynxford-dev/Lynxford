using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data.Tests;

public class QueryableExtensionsTests
{
    [Fact]
    public async Task WhereIf_filters_only_when_its_condition_holds()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await database.AddNoteAsync("First");
        await database.AddNoteAsync("Second");
        await using var db = database.CreateDbContext();

        Assert.Equal(1, await db.Notes.WhereIf(true, n => n.Text == "First").CountAsync());
        Assert.Equal(2, await db.Notes.WhereIf(false, n => n.Text == "First").CountAsync());
    }

    [Fact]
    public async Task FirstOrNotFound_returns_the_row_tracked_so_it_can_be_saved()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync();
        await using var db = database.CreateDbContext();

        var found = await db.Notes.FirstOrNotFoundAsync(n => n.Id == note.Id, "Note not found.");

        Assert.True(found.IsSuccess);
        found.Value.Text = "Changed";
        Assert.True((await db.SaveAsync()).IsSuccess);
    }

    [Fact]
    public async Task FirstOrNotFound_returns_NotFound_with_the_message_when_nothing_matches()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        var missing = Guid.NewGuid();

        var found = await db.Notes.FirstOrNotFoundAsync(n => n.Id == missing, "Note not found.");

        Assert.Equal(Failure.NotFound("Note not found."), found.Failure);
    }

    [Fact]
    public async Task FindOrNotFound_loads_by_key_after_the_filters_before_it()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync("First");
        await using var db = database.CreateDbContext();

        var found = await db.Notes.FindOrNotFoundAsync(note.Id, "Note not found.");
        var filteredOut = await db.Notes.Where(n => n.Text == "Other").FindOrNotFoundAsync(note.Id, "Note not found.");

        Assert.Equal("First", found.Value?.Text);
        Assert.Equal(FailureKind.NotFound, filteredOut.Failure?.Kind);
    }
}
