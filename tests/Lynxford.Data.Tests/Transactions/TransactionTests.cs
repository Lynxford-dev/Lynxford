using Microsoft.EntityFrameworkCore;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

public class TransactionTests
{
    [Fact]
    public async Task A_successful_action_is_committed()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());

        var result = await database.ExecuteInTransactionAsync(async (db, ct) =>
        {
            db.Notes.Add(new Note());
            await db.SaveChangesAsync(ct);
            return Result.Ok();
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await CountNotesAsync(database));
    }

    [Fact]
    public async Task A_failed_action_is_rolled_back_even_after_a_save()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());

        var result = await database.ExecuteInTransactionAsync(async Task<Result<Guid>> (db, ct) =>
        {
            db.Notes.Add(new Note());
            await db.SaveChangesAsync(ct);
            return Failure.Conflict("Someone was first");
        });

        Assert.Equal(FailureKind.Conflict, result.Failure?.Kind);
        Assert.Equal(0, await CountNotesAsync(database));
    }

    [Fact]
    public async Task A_throwing_action_is_rolled_back()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidOperationException>(() => database.ExecuteInTransactionAsync(async Task<Result> (db, ct) =>
        {
            db.Notes.Add(new Note());
            await db.SaveChangesAsync(ct);
            throw new InvalidOperationException();
        }));

        Assert.Equal(0, await CountNotesAsync(database));
    }

    private static async Task<int> CountNotesAsync(TestDatabase database)
    {
        await using var db = database.CreateDbContext();
        return await db.Notes.CountAsync();
    }
}
