using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data.Tests;

public class AuditStampTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public async Task Saving_a_new_entity_stamps_who_created_it_and_when()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);

        var note = await database.AddNoteAsync();

        await using var db = database.CreateDbContext();
        var saved = await db.Notes.SingleAsync(n => n.Id == note.Id);
        Assert.Equal(database.Time.Now.UtcDateTime, saved.CreatedAt);
        Assert.Equal(UserId, saved.CreatedBy);
        Assert.Null(saved.UpdatedAt);
    }

    [Fact]
    public async Task Changing_an_entity_stamps_who_changed_it_last_and_when()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);
        var note = await database.AddNoteAsync();
        database.Time.Now = database.Time.Now.AddHours(1);

        await using (var db = database.CreateDbContext())
        {
            (await db.Notes.SingleAsync(n => n.Id == note.Id)).Text = "Second";
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        var saved = await check.Notes.SingleAsync(n => n.Id == note.Id);
        Assert.Equal(database.Time.Now.UtcDateTime, saved.UpdatedAt);
        Assert.Equal(UserId, saved.UpdatedBy);
    }

    [Fact]
    public async Task Changing_only_an_owned_value_stamps_its_owner()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);
        var note = await database.AddNoteAsync();
        database.Time.Now = database.Time.Now.AddHours(1);

        await using (var db = database.CreateDbContext())
        {
            (await db.Notes.SingleAsync(n => n.Id == note.Id)).Address.City = "Lviv";
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        var saved = await check.Notes.SingleAsync(n => n.Id == note.Id);
        Assert.Equal((database.Time.Now.UtcDateTime, UserId), (saved.UpdatedAt, saved.UpdatedBy));
    }

    [Fact]
    public async Task Replacing_an_owned_value_stamps_its_owner()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);
        var note = await database.AddNoteAsync();
        database.Time.Now = database.Time.Now.AddHours(1);

        await using (var db = database.CreateDbContext())
        {
            (await db.Notes.SingleAsync(n => n.Id == note.Id)).Address = new Model.Address { City = "Lviv" };
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        var saved = await check.Notes.SingleAsync(n => n.Id == note.Id);
        Assert.Equal(database.Time.Now.UtcDateTime, saved.UpdatedAt);
    }

    [Fact]
    public async Task Adding_a_child_does_not_stamp_its_parent()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);
        var note = await database.AddNoteAsync();

        await using (var db = database.CreateDbContext())
        {
            (await db.Notes.SingleAsync(n => n.Id == note.Id)).Comments.Add(new Model.Comment { Text = "Hi" });
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        Assert.Null((await check.Notes.SingleAsync(n => n.Id == note.Id)).UpdatedAt);
    }

    [Fact]
    public async Task Updating_a_detached_entity_keeps_who_created_it_and_when()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);
        var note = await database.AddNoteAsync();

        await using (var db = database.CreateDbContext())
        {
            db.Update(new Model.Note { Id = note.Id, Text = note.Text, Address = new Model.Address { City = "Lviv" } });
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateDbContext();
        var saved = await check.Notes.SingleAsync(n => n.Id == note.Id);
        Assert.Equal((database.Time.Now.UtcDateTime, UserId), (saved.CreatedAt, saved.CreatedBy));
    }

    [Fact]
    public async Task Without_a_signed_in_user_the_stamps_name_nobody()
    {
        await using var database = await TestDatabase.CreateAsync(userId: null);

        var note = await database.AddNoteAsync();

        Assert.Null(note.CreatedBy);
    }

    [Fact]
    public async Task Saving_what_carries_no_stamps_does_not_ask_who_is_signed_in()
    {
        await using var database = await TestDatabase.CreateAsync(new NobodyToAsk());
        await using var db = database.CreateDbContext();
        db.Tags.Add(new Model.Tag { Name = "new" });

        Assert.Equal(1, await db.SaveChangesAsync());
    }

    [Fact]
    public async Task A_synchronous_save_is_refused()
    {
        await using var database = await TestDatabase.CreateAsync(UserId);
        await using var db = database.CreateDbContext();
        db.Notes.Add(new Model.Note());

#pragma warning disable RS0030 // The banned call is the point: the test proves a synchronous save is refused.
        Assert.Throws<NotSupportedException>(() => db.SaveChanges());
#pragma warning restore RS0030
    }

    // A background job in an app whose sign-in state lives in the page.
    private sealed class NobodyToAsk : ICurrentUserId<Guid>
    {
        public ValueTask<Guid?> GetAsync(CancellationToken ct) => throw new InvalidOperationException("No page here");
    }
}
