using FluentValidation;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Tests;

internal sealed record NoteInput(string? Title, string? Text, IReadOnlyList<string> Readers);

/// <summary>The operation behind the test form. <see cref="NoteServer"/> decides how the send ends.</summary>
internal sealed record SaveNote(NoteInput Input, string? Email, int Version) : IOperation<Result>
{
    public static string Permission => "notes.save";

    internal sealed class Validator : AbstractValidator<SaveNote>
    {
        public Validator()
        {
            RuleFor(x => x.Input.Title).NotEmpty().WithMessage("Title is missing");
            RuleFor(x => x.Input.Text).MaximumLength(5).WithMessage("Text is too long");
            RuleFor(x => x.Input.Readers).NotEmpty().WithMessage("Pick a reader");
            RuleFor(x => x.Email).NotEmpty().WithMessage("Email is missing");
            RuleFor(x => x.Version).GreaterThan(0).WithMessage("Version is wrong");
        }
    }

    internal sealed class Rules : DataRules<SaveNote>
    {
        public Rules(NoteServer server) => Check(_ =>
        {
            server.DataRuleRuns++;
            return null;
        });
    }

    internal sealed class Handler(NoteServer server) : ICommandHandler<SaveNote, Result>
    {
        public async ValueTask<Result> Handle(SaveNote command, CancellationToken cancellationToken)
        {
            server.Received.Add(command);
            return await server.Answer(command);
        }
    }
}

internal sealed class NoteServer
{
    public List<SaveNote> Received { get; } = [];
    public int DataRuleRuns { get; set; }
    public Func<SaveNote, Task<Result>> Answer { get; set; } = _ => Task.FromResult(Result.Ok());
}
