using System.Reflection;
using FluentValidation;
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
    public static IServiceCollection AddOperationValidators(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var validators = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsNested: true, IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });
        foreach (var type in validators)
            foreach (var contract in type.GetInterfaces()
                         .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>)))
                services.AddScoped(contract, type);
        return services;
    }
}
