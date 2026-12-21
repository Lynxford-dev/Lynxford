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
