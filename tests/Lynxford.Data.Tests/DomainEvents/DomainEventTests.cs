using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

public sealed class DomainEventTests : IAsyncDisposable
{
    private readonly List<string> handled = [];
    private readonly ServiceProvider services;

    public DomainEventTests() =>
        services = new ServiceCollection()
            .AddSingleton(handled)
            .AddSingleton<IDomainEventHandler<NoteSaved>, Fails>()
            .AddSingleton<IDomainEventHandler<NoteSaved>, Records>()
            .AddSingleton<IDomainEventHandler<NoteTagged>, AddsTag>()
            .BuildServiceProvider();

    public ValueTask DisposeAsync() => services.DisposeAsync();

    [Fact]
    public async Task An_after_save_event_runs_once_the_save_succeeded_even_when_another_handler_fails()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using var db = database.CreateDbContext();
        var note = NoteRaising(new NoteSaved("first"));
        db.Notes.Add(note);

        var saved = await db.SaveAsync();

        Assert.True(saved.IsSuccess);
        Assert.Equal(["first"], handled);
        Assert.Empty(note.DomainEvents);
    }

    [Fact]
    public async Task An_after_save_event_is_dropped_when_the_save_fails()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using (var first = database.CreateDbContext())
        {
            first.Tags.Add(new Tag { Name = "taken" });
            await first.SaveAsync();
        }
        await using var db = database.CreateDbContext();
        db.Notes.Add(NoteRaising(new NoteSaved("lost")));
        db.Tags.Add(new Tag { Name = "taken" });

        var saved = await db.SaveAsync();

        Assert.Equal(FailureCodes.Duplicate, saved.Failure?.Code);
        Assert.Empty(handled);
    }

    [Fact]
    public async Task An_event_of_a_failed_save_goes_with_the_entity_dropped_after_it()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using var db = await FailedSaveAsync(database, NoteRaising(new NoteSaved("lost")));

        db.ChangeTracker.Clear();
        db.Notes.Add(new Note());
        Assert.True((await db.SaveAsync()).IsSuccess);

        Assert.Empty(handled);
    }

    [Fact]
    public async Task An_event_of_a_failed_save_runs_when_the_save_is_tried_again()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using var db = await FailedSaveAsync(database, NoteRaising(new NoteSaved("kept")));

        db.Tags.Local.Single().Name = "free";
        Assert.True((await db.SaveAsync()).IsSuccess);

        Assert.Equal(["kept"], handled);
    }

    [Fact]
    public async Task A_handler_that_cannot_be_created_does_not_fail_the_save()
    {
        // Records asks for a list nobody registered.
        await using var broken = new ServiceCollection().AddScoped<IDomainEventHandler<NoteSaved>, Records>().BuildServiceProvider();
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), broken);
        await using var db = database.CreateDbContext();
        db.Notes.Add(NoteRaising(new NoteSaved("x")));

        Assert.True((await db.SaveAsync()).IsSuccess);
    }

    [Fact]
    public async Task Events_are_refused_inside_a_transaction_scope()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        using var scope = new System.Transactions.TransactionScope(System.Transactions.TransactionScopeAsyncFlowOption.Enabled);
        await using var db = database.CreateDbContext();
        db.Notes.Add(NoteRaising(new NoteSaved("undone")));

        await Assert.ThrowsAsync<NotSupportedException>(() => db.SaveAsync());
        Assert.Empty(handled);
    }

    [Fact]
    public async Task A_commit_that_cannot_dispatch_is_refused_before_it_happens()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using (var db = database.CreateDbContext())
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            db.Notes.Add(NoteRaising(new NoteSaved("x")));
            await db.SaveAsync();
            Assert.Throws<InvalidOperationException>(transaction.Commit);
        }

        await using var after = database.CreateDbContext();
        Assert.False(await after.Notes.AnyAsync());
    }

    [Fact]
    public async Task Handlers_that_raise_events_for_ever_are_stopped()
    {
        await using var loop = new ServiceCollection().AddSingleton<IDomainEventHandler<NoteLooped>, RaisesAgain>().BuildServiceProvider();
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), loop);
        await using var db = database.CreateDbContext();
        db.Notes.Add(NoteRaising(new NoteLooped()));

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveAsync());
    }

    private static async Task<TestDbContext> FailedSaveAsync(TestDatabase database, Note note)
    {
        await using (var first = database.CreateDbContext())
        {
            first.Tags.Add(new Tag { Name = "taken" });
            await first.SaveAsync();
        }
        var db = database.CreateDbContext();
        db.Notes.Add(note);
        db.Tags.Add(new Tag { Name = "taken" });
        Assert.Equal(FailureCodes.Duplicate, (await db.SaveAsync()).Failure?.Code);
        return db;
    }

    [Fact]
    public async Task What_a_before_save_handler_adds_is_saved_with_the_rest()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using (var db = database.CreateDbContext())
        {
            db.Notes.Add(NoteRaising(new NoteTagged("urgent")));
            await db.SaveAsync();
        }

        await using var check = database.CreateDbContext();
        Assert.Equal(["urgent"], await check.Tags.Select(t => t.Name).ToListAsync());
        Assert.Equal(1, await check.Notes.CountAsync());
    }

    [Fact]
    public async Task A_failing_before_save_handler_fails_the_whole_save()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        await using (var db = database.CreateDbContext())
        {
            db.Notes.Add(NoteRaising(new NoteTagged(AddsTag.Refused)));
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveAsync());
        }

        await using var check = database.CreateDbContext();
        Assert.Equal(0, await check.Notes.CountAsync());
    }

    [Fact]
    public async Task Inside_a_transaction_an_after_save_event_waits_for_the_commit()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);
        var handledBeforeCommit = -1;

        var result = await database.ExecuteInTransactionAsync(async (db, ct) =>
        {
            db.Notes.Add(NoteRaising(new NoteSaved("committed")));
            await db.SaveChangesAsync(ct);
            handledBeforeCommit = handled.Count;
            return Result.Ok();
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(0, handledBeforeCommit);
        Assert.Equal(["committed"], handled);
    }

    [Fact]
    public async Task A_rolled_back_transaction_drops_its_after_save_events()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid(), services);

        await database.ExecuteInTransactionAsync(async Task<Result> (db, ct) =>
        {
            db.Notes.Add(NoteRaising(new NoteSaved("rolled back")));
            await db.SaveChangesAsync(ct);
            return Failure.Conflict("Someone was first");
        });

        Assert.Empty(handled);
    }

    [Fact]
    public async Task The_raised_events_are_not_part_of_the_model()
    {
        await using var database = await TestDatabase.CreateAsync(Guid.NewGuid());
        await using var db = database.CreateDbContext();

        var note = db.Model.FindEntityType(typeof(Note))!;

        Assert.Null(note.FindProperty(nameof(Note.DomainEvents)));
        Assert.Null(note.FindNavigation(nameof(Note.DomainEvents)));
    }

    private static Note NoteRaising(IDomainEvent domainEvent)
    {
        var note = new Note();
        note.DomainEvents.Add(domainEvent);
        return note;
    }

    private sealed record NoteSaved(string Text) : IDomainEvent;

    private sealed record NoteTagged(string Tag) : IDomainEvent
    {
        public DispatchAt DispatchAt => DispatchAt.BeforeSave;
    }

    private sealed record NoteLooped : IDomainEvent
    {
        public DispatchAt DispatchAt => DispatchAt.BeforeSave;
    }

    private sealed class RaisesAgain : IDomainEventHandler<NoteLooped>
    {
        public Task HandleAsync(NoteLooped domainEvent, DbContext db, CancellationToken ct)
        {
            db.Set<Note>().Local.Single().DomainEvents.Add(new NoteLooped());
            return Task.CompletedTask;
        }
    }

    private sealed class Records(List<string> handled) : IDomainEventHandler<NoteSaved>
    {
        public Task HandleAsync(NoteSaved domainEvent, DbContext db, CancellationToken ct)
        {
            handled.Add(domainEvent.Text);
            return Task.CompletedTask;
        }
    }

    // Registered first: proves a failing AfterSave handler neither fails the save nor stops the next one.
    private sealed class Fails : IDomainEventHandler<NoteSaved>
    {
        public Task HandleAsync(NoteSaved domainEvent, DbContext db, CancellationToken ct) =>
            throw new InvalidOperationException("The handler broke.");
    }

    private sealed class AddsTag : IDomainEventHandler<NoteTagged>
    {
        public const string Refused = "refused";

        public Task HandleAsync(NoteTagged domainEvent, DbContext db, CancellationToken ct)
        {
            if (domainEvent.Tag == Refused) throw new InvalidOperationException("The handler broke.");
            db.Set<Tag>().Add(new Tag { Name = domainEvent.Tag });
            return Task.CompletedTask;
        }
    }
}
