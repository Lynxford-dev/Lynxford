using Microsoft.EntityFrameworkCore;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests.Concurrency;

public class ExpectVersionTests
{
    [Fact]
    public async Task The_version_is_checked_for_a_soft_deleted_entity_when_only_its_collection_changes()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();
        var parcel = new Parcel { Title = "Gift" };
        db.Parcels.Add(parcel);
        await db.SaveChangesAsync();
        var old = parcel.RowVersion;
        parcel.Title = "Newer";
        await db.SaveChangesAsync();

        db.ExpectVersion(parcel, old);
        parcel.Items.Add(new ParcelItem { Text = "Book" });

        Assert.Equal(FailureCodes.Concurrency, (await db.SaveAsync()).Failure?.Code);
    }

    [Fact]
    public async Task The_database_gives_a_saved_row_its_version()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());

        var tag = await AddTagAsync(database);

        Assert.NotEmpty(tag.RowVersion);
    }

    [Fact]
    public async Task Saving_an_edit_of_the_version_the_form_was_loaded_with_succeeds_and_gives_a_new_version()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var loadedVersion = (await AddTagAsync(database)).RowVersion;
        await using var db = database.CreateDbContext();
        var tag = await db.Tags.SingleAsync();

        db.ExpectVersion(tag, loadedVersion);
        tag.Name = "Mine";
        var result = await db.SaveAsync();

        Assert.True(result.IsSuccess);
        Assert.NotEqual(loadedVersion, tag.RowVersion);
    }

    [Fact]
    public async Task Saving_an_edit_of_a_version_someone_else_has_changed_is_a_concurrency_conflict()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var loadedVersion = (await AddTagAsync(database)).RowVersion;
        await using (var theirs = database.CreateDbContext())
            await theirs.Tags.ExecuteUpdateAsync(s => s.SetProperty(t => t.Name, "Theirs"));
        await using var db = database.CreateDbContext();
        var tag = await db.Tags.SingleAsync();

        db.ExpectVersion(tag, loadedVersion);
        tag.Name = "Mine";
        var result = await db.SaveAsync();

        Assert.Equal(FailureCodes.Concurrency, result.Failure?.Code);
    }

    // The entity itself is untouched: only rows of its collections change.
    [Fact]
    public async Task A_save_that_changes_only_other_rows_still_checks_the_version()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var loadedVersion = (await AddTagAsync(database)).RowVersion;
        await using (var theirs = database.CreateDbContext())
            await theirs.Tags.ExecuteUpdateAsync(s => s.SetProperty(t => t.Name, "Theirs"));
        await using var db = database.CreateDbContext();
        var tag = await db.Tags.SingleAsync();

        db.ExpectVersion(tag, loadedVersion);
        db.Add(new Note { Text = "Mine" });
        var result = await db.SaveAsync();

        Assert.Equal(FailureCodes.Concurrency, result.Failure?.Code);
        await using var after = database.CreateDbContext();
        Assert.Empty(await after.Set<Note>().ToListAsync());
    }

    [Fact]
    public async Task A_save_that_changes_only_other_rows_still_gives_a_new_version()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var loadedVersion = (await AddTagAsync(database)).RowVersion;
        await using var db = database.CreateDbContext();
        var tag = await db.Tags.SingleAsync();

        db.ExpectVersion(tag, loadedVersion);
        db.Add(new Note { Text = "Mine" });
        var result = await db.SaveAsync();

        Assert.True(result.IsSuccess);
        Assert.NotEqual(loadedVersion, tag.RowVersion);
        Assert.Equal("First", tag.Name);
    }

    // The test clock stands still, so the audit stamps of both saves are equal.
    [Fact]
    public async Task An_audited_entity_checks_the_version_even_when_its_stamps_do_not_change()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var article = new Article { Title = "First" };
        await using (var theirs = database.CreateDbContext())
        {
            theirs.Articles.Add(article);
            await theirs.SaveChangesAsync();
        }
        var loadedVersion = article.RowVersion;
        await using (var theirs = database.CreateDbContext())
        {
            (await theirs.Articles.SingleAsync()).Title = "Theirs";
            await theirs.SaveChangesAsync();
        }
        await using var db = database.CreateDbContext();

        db.ExpectVersion(await db.Articles.SingleAsync(), loadedVersion);
        db.Add(new Note { Text = "Mine" });
        var result = await db.SaveAsync();

        Assert.Equal(FailureCodes.Concurrency, result.Failure?.Code);
    }

    private static async Task<Tag> AddTagAsync(TestDatabase database)
    {
        var tag = new Tag { Name = "First" };
        await using var db = database.CreateDbContext();
        db.Tags.Add(tag);
        await db.SaveChangesAsync();
        return tag;
    }
}
