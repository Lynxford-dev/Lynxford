using FluentValidation;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Tests;

/// <summary>The operation behind <see cref="ContactsForm"/>: a list whose rows come and go. The server refuses "taken".</summary>
internal sealed record SaveContacts(List<ContactRow> Contacts) : IOperation<Result>
{
    public static string Permission => "contacts.save";

    internal sealed class Validator : AbstractValidator<SaveContacts>
    {
        public Validator() => RuleForEach(x => x.Contacts).ChildRules(row =>
            row.RuleFor(x => x.Email).Must(email => email != "wrong").WithMessage("Email is wrong"));
    }

    internal sealed class Handler : ICommandHandler<SaveContacts, Result>
    {
        public ValueTask<Result> Handle(SaveContacts command, CancellationToken cancellationToken)
        {
            var taken = command.Contacts.FindIndex(c => c.Email == "taken");
            return ValueTask.FromResult(taken < 0
                ? Result.Ok()
                : Result.Fail(Failure.Validation([new FieldError($"Contacts[{taken}].Email", "Email is taken")])));
        }
    }
}

internal sealed class ContactRow
{
    public string? Email { get; set; }
}
