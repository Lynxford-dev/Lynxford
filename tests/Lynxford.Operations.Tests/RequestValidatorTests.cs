using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations.Tests;

public sealed class RequestValidatorTests : IDisposable
{
    private readonly ServiceProvider services;

    public RequestValidatorTests()
    {
        var registered = new ServiceCollection();
        registered.AddScoped<OperationScope>();
        registered.AddScoped<IValidator<Order>, OrderValidator>();
        registered.AddScoped<IValidator<Order>, OrderDataRules>();
        services = registered.BuildServiceProvider(validateScopes: true);
    }

    public void Dispose() => services.Dispose();

    [Fact]
    public async Task Every_broken_field_is_reported_and_the_data_rules_do_not_run()
    {
        using var circuit = services.CreateScope();

        var failure = await new RequestValidator(circuit.ServiceProvider).ValidateAsync(new Order("", 0));

        Assert.Equal(["Name", "Count"], failure!.Errors.Select(e => e.Field));
    }

    [Fact]
    public async Task A_valid_request_has_no_failure()
    {
        using var circuit = services.CreateScope();

        Assert.Null(await new RequestValidator(circuit.ServiceProvider).ValidateAsync(new Order("Paper", 1)));
    }

    [Fact]
    public async Task An_operation_without_a_validator_is_valid()
    {
        using var circuit = services.CreateScope();

        Assert.Null(await new RequestValidator(circuit.ServiceProvider).ValidateAsync(new Unchecked()));
    }

    internal sealed record Order(string Name, int Count) : ICommand<Result>;

    internal sealed record Unchecked : ICommand<Result>;

    private sealed class OrderValidator : AbstractValidator<Order>
    {
        // Takes a scoped service: resolved from the circuit's root it would throw.
        public OrderValidator(OperationScope scope)
        {
            RuleFor(x => x.Name).NotEmpty().When(_ => scope.IsOperation);
            RuleFor(x => x.Count).GreaterThan(0);
        }
    }

    private sealed class OrderDataRules : DataRules<Order>
    {
        public OrderDataRules() => Check(_ => throw new InvalidOperationException("Data rules read the database"));
    }
}
