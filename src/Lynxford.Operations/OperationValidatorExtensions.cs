using System.Reflection;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>Registers the validators the pipeline runs.</summary>
public static class OperationValidatorExtensions
{
    /// <summary>
    /// Registers, scoped, every validator nested in a type of <paramref name="assemblies"/> (an operation's
    /// <c>Validator</c> and <c>DataRules</c>), internal ones too. A top-level validator is a part other validators build
    /// by hand with what they need (<c>new ProfileValidator(orgForm)</c>) and stays out of the container, which could
    /// not create it.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// A top-level validator checks a whole operation: left out, it would silently never run.
    /// </exception>
    public static IServiceCollection AddOperationValidators(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var validators = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>))
                .Select(i => (Contract: i, Type: t)))
            .ToLookup(v => v.Type.IsNested);

        var neverRun = validators[false]
            .Where(v => typeof(IMessage).IsAssignableFrom(v.Contract.GetGenericArguments()[0]))
            .Select(v => v.Type.Name)
            .ToList();
        if (neverRun.Count > 0)
            throw new InvalidOperationException(
                $"These validators check an operation but are not nested in it, so they would never run: {string.Join(", ", neverRun)}");

        foreach (var (contract, type) in validators[true])
            services.AddScoped(contract, type);
        return services;
    }
}
