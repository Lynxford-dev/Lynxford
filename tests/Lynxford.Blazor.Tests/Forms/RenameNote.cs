using FluentValidation;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Tests;

/// <summary>An operation the user fills in directly: <see cref="RenameNoteForm"/> has no form class of its own.</summary>
internal sealed record RenameNote : IOperation<Result<int>>
{
    public static string Permission => "notes.rename";

    public string? Title { get; set; }

    internal sealed class Validator : AbstractValidator<RenameNote>
    {
        public Validator() => RuleFor(x => x.Title).NotEmpty().WithMessage("Title is missing");
    }

    internal sealed class Handler(RenameServer server) : ICommandHandler<RenameNote, Result<int>>
    {
        public async ValueTask<Result<int>> Handle(RenameNote command, CancellationToken cancellationToken)
        {
            await server.Release.WaitAsync(cancellationToken);
            server.Saved = command.Title;
            return 7;
        }
    }
}

internal sealed class RenameServer : IDisposable
{
    public SemaphoreSlim Release { get; } = new(0);
    public string? Saved { get; set; }
    public void Dispose() => Release.Dispose();
}
