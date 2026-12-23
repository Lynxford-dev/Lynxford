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
        var properties = type.GetProperties();
        // The binder ignores the word "required" and would leave null.
        var problems = properties
            .Where(p => p.IsDefined(typeof(RequiredMemberAttribute)) && IsEmpty(section.GetSection(p.Name)))
            .Select(p => $"{section.Path}:{p.Name} is missing")
            // The names only: the binder's own message carries the value, which may be a secret.
            .Concat(properties.Where(p => !CanRead(section.GetSection(p.Name), p.PropertyType))
                .Select(p => $"{section.Path}:{p.Name} is not a valid {p.PropertyType.Name}"))
            .ToList();
        Refuse(type, problems);

        var settings = Activator.CreateInstance(type, nonPublic: true)!;
        section.Bind(settings);

        var broken = new List<ValidationResult>();
        Validator.TryValidateObject(settings, new ValidationContext(settings), broken, validateAllProperties: true);
        Refuse(type, broken.ConvertAll(b => $"{section.Path}: {b.ErrorMessage}"));
        return settings;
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
