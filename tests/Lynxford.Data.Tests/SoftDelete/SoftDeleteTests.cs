using Microsoft.EntityFrameworkCore;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

public class SoftDeleteTests
{
    [Fact]
    public async Task Removing_keeps_the_row_and_marks_it_deleted()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync();

        await RemoveAsync(database, note.Id);

        await using var db = database.CreateDbContext();
        var row = await db.Notes.IgnoreQueryFilters([ISoftDelete.FilterName]).SingleAsync(n => n.Id == note.Id);
        Assert.Equal(database.Time.Now.UtcDateTime, row.DeletedAt);
    }

    [Fact]
    public async Task A_deleted_row_is_hidden_from_queries()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync();

        await RemoveAsync(database, note.Id);

        await using var db = database.CreateDbContext();
        Assert.False(await db.Notes.AnyAsync(n => n.Id == note.Id));
    }

    [Fact]
    public async Task Owned_values_survive_a_soft_delete()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync();

        await RemoveAsync(database, note.Id);

        await using var db = database.CreateDbContext();
        var row = await db.Notes.IgnoreQueryFilters([ISoftDelete.FilterName]).SingleAsync(n => n.Id == note.Id);
        Assert.Equal("Kyiv", row.Address.City);
    }

    [Fact]
    public async Task A_child_that_is_not_soft_deleted_follows_its_map_cascade_deletes_it()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await AddNoteWithChildrenAsync(database, withAttachment: false);

        await RemoveAsync(database, note.Id);

        await using var db = database.CreateDbContext();
        Assert.Equal(0, await db.Set<Comment>().CountAsync());
    }

    [Fact]
    public async Task A_child_that_is_not_soft_deleted_follows_its_map_restrict_refuses_the_removal()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await AddNoteWithChildrenAsync(database, withAttachment: true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => RemoveAsync(database, note.Id));
    }

    [Fact]
    public async Task A_bulk_delete_of_a_soft_deleted_entity_is_refused()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await database.AddNoteAsync();
        await using var db = database.CreateDbContext();

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Notes.ExecuteDeleteAsync());

        Assert.Equal(1, await db.Notes.CountAsync());
    }

    [Fact]
    public async Task Saving_a_stale_form_does_not_bring_back_a_row_deleted_meanwhile()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync();
        var form = new Note { Id = note.Id, Text = note.Text, Address = new Address { City = "Lviv" } };

        await RemoveAsync(database, note.Id);
        await using (var db = database.CreateDbContext())
        {
            db.Notes.Update(form);
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        Assert.False(await check.Notes.AnyAsync(n => n.Id == note.Id));
    }

    [Fact]
    public async Task Clearing_deleted_at_on_a_loaded_row_restores_it()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        var note = await database.AddNoteAsync();
        await RemoveAsync(database, note.Id);

        await using (var db = database.CreateDbContext())
        {
            var deleted = await db.Notes.IgnoreQueryFilters([ISoftDelete.FilterName]).SingleAsync(n => n.Id == note.Id);
            deleted.DeletedAt = null;
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        Assert.True(await check.Notes.AnyAsync(n => n.Id == note.Id));
    }

    private static async Task<Note> AddNoteWithChildrenAsync(TestDatabase database, bool withAttachment)
    {
        var note = new Note { Text = "First" };
        note.Comments.Add(new Comment { Text = "Nice" });
        if (withAttachment)
            note.Attachments.Add(new Attachment { FileName = "scan.pdf" });
        await using var db = database.CreateDbContext();
        db.Notes.Add(note);
        await db.SaveChangesAsync();
        return note;
    }

    // Loads the children too: EF cascades only to what it tracks, and a form that edits a note usually has them.
    private static async Task RemoveAsync(TestDatabase database, Guid noteId)
    {
        await using var db = database.CreateDbContext();
        db.Notes.Remove(await db.Notes.Include(n => n.Comments).Include(n => n.Attachments).SingleAsync(n => n.Id == noteId));
        await db.SaveChangesAsync();
    }
}
