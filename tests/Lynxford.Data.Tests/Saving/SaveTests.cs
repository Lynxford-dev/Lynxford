using Microsoft.EntityFrameworkCore;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

public class SaveTests
{
    [Fact]
    public async Task A_save_that_succeeds_is_ok()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        db.Tags.Add(new Tag { Name = "urgent" });

        var result = await db.SaveAsync();

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task A_save_given_a_value_returns_it()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        db.Tags.Add(new Tag { Name = "urgent" });

        var result = await db.SaveAsync("saved", CancellationToken.None);

        Assert.Equal("saved", result.Value);
    }

    [Fact]
    public async Task A_failed_save_given_a_value_returns_the_failure()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        db.Labels.AddRange(new Label { Name = "urgent" }, new Label { Name = "urgent" });

        var result = await db.SaveAsync("saved", CancellationToken.None);

        Assert.Equal(Failure.Conflict(Label.Taken), result.Failure);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task A_value_already_taken_is_a_duplicate_conflict()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using (var first = database.CreateDbContext())
        {
            first.Tags.Add(new Tag { Name = "urgent" });
            await first.SaveChangesAsync();
        }
        await using var db = database.CreateDbContext();
        db.Tags.Add(new Tag { Name = "urgent" });

        var result = await db.SaveAsync();

        Assert.Equal(FailureKind.Conflict, result.Failure?.Kind);
        Assert.Equal(FailureCodes.Duplicate, result.Failure?.Code);
    }

    [Fact]
    public async Task A_duplicate_on_an_index_with_its_own_message_reports_that_message()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        db.Labels.AddRange(new Label { Name = "urgent" }, new Label { Name = "urgent" });

        var result = await db.SaveAsync();

        Assert.Equal(Failure.Conflict(Label.Taken), result.Failure);
    }

    [Fact]
    public async Task A_row_someone_else_changed_first_is_a_concurrency_conflict()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync("First");
        await using var mine = database.CreateDbContext();
        var myCopy = await mine.Notes.SingleAsync(n => n.Id == note.Id);
        await using (var theirs = database.CreateDbContext())
        {
            (await theirs.Notes.SingleAsync(n => n.Id == note.Id)).Text = "Theirs";
            await theirs.SaveChangesAsync();
        }
        myCopy.Text = "Mine";

        var result = await mine.SaveAsync();

        Assert.Equal(FailureCodes.Concurrency, result.Failure?.Code);
    }

    [Fact]
    public async Task Any_other_save_error_is_thrown()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        db.Tags.Add(new Tag { Name = null! });

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveAsync());
    }
}
