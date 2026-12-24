using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

// Registers ISettings classes by their interfaces. They are read on first use, not here: a test host adds its configuration
// after the app's own registrations.
internal static class SettingsLoader
{
    public static void Add(IServiceCollection services, IConfiguration configuration, IEnumerable<Type> settingsTypes)
    {
        var contracts = settingsTypes.SelectMany(type => AddOne(services, configuration, type)).ToList();
        if (contracts.Count > 0)
            services.AddStartupCheck(provider => CheckAll(provider, contracts));
    }

    private static List<Type> AddOne(IServiceCollection services, IConfiguration configuration, Type type)
    {
        var contracts = type.GetInterfaces()
            .Where(i => i != typeof(ISettings) && i.Namespace?.StartsWith("System", StringComparison.Ordinal) != true)
            .ToList();
        if (contracts.Count == 0)
            throw new InvalidOperationException($"{type.Name} needs an interface of its own, I{type.Name}: the code asks for that, never for the class.");

        services.AddSingleton(type, _ => Load(type, configuration));
        foreach (var contract in contracts)
            services.AddSingleton(contract, provider => provider.GetRequiredService(type));
        return contracts;
    }

    // Every wrong setting of the app at once, not one per restart. A contract that a test has replaced passes as it is.
    private static void CheckAll(IServiceProvider provider, List<Type> contracts)
    {
        var problems = new List<string>();
        foreach (var contract in contracts)
        {
            try
            {
                provider.GetRequiredService(contract);
            }
            catch (InvalidOperationException e)
            {
                problems.Add(e.Message);
            }
        }

        if (problems.Count > 0)
            throw new InvalidOperationException(string.Join(Environment.NewLine, problems.Distinct()));
    }

    private static object Load(Type type, IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionOf(type));
        Refuse(type, [.. Misread(section, type)]);

        var settings = Activator.CreateInstance(type, nonPublic: true)!;
        section.Bind(settings);

        Refuse(type, [.. Broken(section, settings)]);
        return settings;
    }

    // What the binder would pass over in silence: it ignores the word "required" and leaves null, and drops an item of a list
    // that it cannot read. The names only: its own message carries the value, which may be a secret.
    private static IEnumerable<string> Misread(IConfigurationSection section, Type type) =>
        type.GetProperties().SelectMany(p =>
        {
            var value = section.GetSection(p.Name);
            return p.IsDefined(typeof(RequiredMemberAttribute)) && IsEmpty(value) ? [$"{value.Path} is missing"] : MisreadValue(value, p.PropertyType);
        });

    private static IEnumerable<string> MisreadValue(IConfigurationSection value, Type type)
    {
        if (!value.GetChildren().Any()) return CanRead(value, type) ? [] : [$"{value.Path} is not a valid {type.Name}"];
        return ItemOf(type) is { } item ? value.GetChildren().SelectMany(v => MisreadValue(v, item)) : Misread(value, type);
    }

    // The rules of a class inside the settings too: the validator itself looks at the outer one only.
    private static IEnumerable<string> Broken(IConfigurationSection section, object settings)
    {
        var broken = new List<ValidationResult>();
        Validator.TryValidateObject(settings, new ValidationContext(settings), broken, validateAllProperties: true);
        return broken.Select(b => $"{section.Path}: {b.ErrorMessage}").Concat(settings.GetType().GetProperties()
            .Select(p => (Section: section.GetSection(p.Name), Property: p))
            .Where(p => p.Section.GetChildren().Any())
            .SelectMany(p => Inside(p.Property.GetValue(settings)).SelectMany(inner => Broken(p.Section, inner))));
    }

    private static IEnumerable<object> Inside(object? value) => value switch
    {
        null => [],
        IDictionary pairs => pairs.Values.OfType<object>().Where(HasRules),
        IEnumerable items => items.OfType<object>().Where(HasRules),
        _ => [value],
    };

    private static bool HasRules(object item) => !item.GetType().IsValueType && item is not string;

    // The type of what a list or a dictionary holds; null when it is a class with properties of its own.
    private static Type? ItemOf(Type type)
    {
        var item = type.GetInterfaces().Append(type)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];
        return item is { IsGenericType: true } && item.GetGenericTypeDefinition() == typeof(KeyValuePair<,>) ? item.GetGenericArguments()[1] : item;
    }

    private static void Refuse(Type type, List<string> problems)
    {
        if (problems.Count > 0)
            throw new InvalidOperationException($"{type.Name}: {string.Join("; ", problems)}.");
    }

    private static bool IsEmpty(IConfigurationSection value) => string.IsNullOrWhiteSpace(value.Value) && !value.GetChildren().Any();

    private static bool CanRead(IConfigurationSection value, Type type)
    {
        try
        {
            value.Get(type);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    // A static abstract member is reached only through a type parameter.
    private static string SectionOf(Type type) =>
        (string)typeof(SettingsLoader).GetMethod(nameof(Section), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(type).Invoke(null, null)!;

    private static string Section<T>() where T : ISettings => T.Section;
}
