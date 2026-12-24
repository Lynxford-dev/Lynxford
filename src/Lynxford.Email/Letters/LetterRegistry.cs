using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

// Every letter and its view, found once at startup. A letter nobody can draw stops the app there, not the first user.
internal sealed class LetterRegistry
{
    private readonly Dictionary<string, Entry> letters;

    public LetterRegistry(IEnumerable<Assembly> assemblies)
    {
        var types = assemblies.Distinct().SelectMany(a => a.GetTypes()).Where(t => t is { IsAbstract: false, ContainsGenericParameters: false }).ToList();

        var views = types.Select(t => (View: t, Letter: LetterOf(t))).Where(v => v.Letter is not null).ToLookup(v => v.Letter!, v => v.View);
        var found = types.Where(IsLetter).ToList();
        Refuse(found.Where(l => DrawsItself(l) && (views[l].Any() || HasServices(l))).Select(l => l.Name),
            "These letters draw themselves: their markup reads its own properties, so @inherits LetterView and @inject do not work in them");
        Refuse(found.Where(l => DrawsItself(l) && HasLifecycle(l)).Select(l => l.Name),
            "These letters draw themselves and are never started as a component, so OnInitialized, OnParametersSet and the like would not run; " +
            "compute in a property");
        Refuse(found.Where(l => !DrawsItself(l) && views[l].Count() != 1).Select(l => l.Name),
            "These letters need exactly one view (a .razor with @inherits LetterView<TheLetter>)");
        Refuse(found.GroupBy(l => l.Name).Where(g => g.Count() > 1).Select(g => g.Key),
            "The journal knows a letter by the name of its type, and these names are used twice");

        Refuse(found.Where(l => string.IsNullOrWhiteSpace(l.GetCustomAttribute<DisplayAttribute>()?.Name)).Select(l => l.Name),
            "The journal and the gallery would show the name of the class; put [Display(Name = \"…\")] on these letters");

        letters = found.Select(l => Read(l, DrawsItself(l) ? l : views[l].Single())).ToDictionary(e => e.Info.Key);
        Refuse(letters.Values.Where(e => e.Info.Samples == 0).Select(e => e.Info.Key), "These letters have no samples");
        All = [.. letters.Values.Select(e => e.Info).OrderBy(i => i.Group).ThenBy(i => i.Name)];
    }

    public IReadOnlyList<LetterInfo> All { get; }

    public Type ViewOf(ILetter letter) =>
        letters.TryGetValue(letter.GetType().Name, out var entry) && entry.Letter == letter.GetType()
            ? entry.View
            : throw new InvalidOperationException(
                $"{letter.GetType().Name} is not among the app's letters: give its assembly to AddLynxfordEmail.");

    public ILetter? Sample(string key, int number) =>
        letters.TryGetValue(key, out var entry) && number >= 0 && number < entry.Info.Samples ? entry.Samples()[number] : null;

    private static bool IsLetter(Type type) =>
        type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ILetter<>));

    private static bool DrawsItself(Type letter) => letter.IsSubclassOf(typeof(ComponentBase));

    private static bool HasServices(Type letter) =>
        letter.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(p => p.IsDefined(typeof(InjectAttribute)));

    private static bool HasLifecycle(Type letter) =>
        letter.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(m => m.IsVirtual
            && m.DeclaringType != typeof(ComponentBase) && m.GetBaseDefinition().DeclaringType == typeof(ComponentBase) && m.Name != "BuildRenderTree");

    private static Type? LetterOf(Type view)
    {
        for (var type = view.BaseType; type is not null; type = type.BaseType)
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(LetterView<>))
                return type.GetGenericArguments()[0];
        return null;
    }

    private static Entry Read(Type letter, Type view)
    {
        // The one reflective call: a static member of an interface is reached only through a type parameter.
        var samples = typeof(LetterRegistry).GetMethod(nameof(SamplesOf), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(letter).CreateDelegate<Func<IReadOnlyList<ILetter>>>();
        var display = letter.GetCustomAttribute<DisplayAttribute>()!;
        var info = new LetterInfo(letter.Name, display.GetName()!, display.GetDescription(), display.GetGroupName(),
            samples().Count, samples() is not [var first, ..] || first.KeepContent);
        return new(info, letter, view, samples);
    }

    private static IReadOnlyList<ILetter> SamplesOf<T>() where T : class, ILetter<T> => T.Samples;

    private static void Refuse(IEnumerable<string> offenders, string why)
    {
        var names = string.Join(", ", offenders.Order());
        if (names.Length > 0) throw new InvalidOperationException($"{why}: {names}.");
    }

    private sealed record Entry(LetterInfo Info, Type Letter, Type View, Func<IReadOnlyList<ILetter>> Samples);
}
