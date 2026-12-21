using FluentValidation;
using Mediator;

namespace Lynxford.Operations.Tests;

// A message and the pieces around it, as an app writes them; behaviours are called the way the generated pipeline does.
internal sealed record CreateNote(string Text) : IOperation<Result<Guid>>
{
    public static string Permission => "Notes.Create";

    internal sealed class Validator : AbstractValidator<CreateNote>
    {
        public Validator() => RuleFor(x => x.Text).NotEmpty().WithMessage("Text is required.");
    }
}

internal static class Pipeline
{
    // The handler at the end of the pipeline: counts its calls, answers with what it is given.
    public static MessageHandlerDelegate<CreateNote, Result<Guid>> Handler(Action reached, Result<Guid>? answer = null) =>
        (_, _) =>
        {
            reached();
            return ValueTask.FromResult(answer ?? Result.Ok(Guid.NewGuid()));
        };
}
