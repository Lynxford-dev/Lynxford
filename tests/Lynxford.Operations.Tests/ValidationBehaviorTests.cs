using FluentValidation;

namespace Lynxford.Operations.Tests;

public class ValidationBehaviorTests
{
    [Fact]
    public async Task An_invalid_request_never_reaches_the_handler()
    {
        var reached = false;
        var behavior = new ValidationBehavior<CreateNote, Result<Guid>>([new CreateNote.Validator()]);

        var result = await behavior.Handle(new CreateNote(""), Pipeline.Handler(() => reached = true), default);

        Assert.False(reached);
        Assert.Equal(FailureKind.Validation, result.Failure?.Kind);
        Assert.Equal("Text", Assert.Single(result.Failure!.Errors).Field);
    }

    [Fact]
    public async Task Data_rules_never_run_for_a_request_that_breaks_its_own_rules()
    {
        // Registered first on purpose: the behaviour, not the registration, puts data rules last.
        var behavior = new ValidationBehavior<CreateNote, Result<Guid>>([new Unreachable(), new CreateNote.Validator()]);

        var result = await behavior.Handle(new CreateNote(""), Pipeline.Handler(() => { }), default);

        Assert.Equal("Text", Assert.Single(result.Failure!.Errors).Field);
    }

    [Fact]
    public async Task Every_broken_data_rule_comes_back_at_once()
    {
        var behavior = new ValidationBehavior<CreateNote, Result<Guid>>([new CreateNote.Validator(), new TwoBroken()]);

        var result = await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => { }), default);

        Assert.Equal(["Text", "Tags"], result.Failure!.Errors.Select(e => e.Field));
    }

    [Fact]
    public async Task A_valid_request_reaches_the_handler()
    {
        var reached = false;
        var behavior = new ValidationBehavior<CreateNote, Result<Guid>>([new CreateNote.Validator(), new TwoBroken(pass: true)]);

        var result = await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => reached = true), default);

        Assert.True(reached);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Every_check_runs_and_only_the_broken_ones_are_reported()
    {
        var result = await new Checks().ValidateAsync(new CreateNote("x"));

        Assert.Equal(["Text", "Tags"], result.Errors.Select(e => e.PropertyName));
    }

    private sealed class Checks : DataRules<CreateNote>
    {
        public Checks()
        {
            Check((_, _) => Task.FromResult<Failure?>(Failure.Validation("This text is taken.", "Text")));
            Check((_, _) => Task.FromResult<Failure?>(null));
            Check(_ => Failure.Validation("No such tag.", "Tags"));
        }
    }

    private sealed class Unreachable : DataRules<CreateNote>
    {
        public Unreachable() => RuleFor(x => x).Custom((_, _) => throw new InvalidOperationException("Data rules ran."));
    }

    private sealed class TwoBroken : DataRules<CreateNote>
    {
        public TwoBroken(bool pass = false) => RuleFor(x => x).CustomAsync(async (_, context, _) =>
        {
            await Task.Yield();
            if (pass) return;
            Add(context, Failure.Validation("This text is taken.", "Text"));
            Add(context, null);
            Add(context, Failure.Validation("No such tag.", "Tags"));
        });
    }

    [Fact]
    public async Task A_read_with_a_validator_is_checked_too()
    {
        var behavior = new ValidationBehavior<ListNotes, Result<int>>([new ListNotes.Validator()]);

        var answer = await behavior.Handle(new ListNotes(5000), (_, _) => throw new InvalidOperationException("Not reached"), default);

        Assert.Equal(FailureKind.Validation, answer.Failure!.Kind);
    }

    internal sealed record ListNotes(int Take) : IReadOperation<Result<int>>
    {
        public static string Permission => "Notes.Read";

        internal sealed class Validator : FluentValidation.AbstractValidator<ListNotes>
        {
            public Validator() => FluentValidation.DefaultValidatorExtensions.LessThan(RuleFor(x => x.Take), 100);
        }
    }
}
