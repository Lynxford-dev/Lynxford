using System.Reflection;

namespace Lynxford.Notifications;

internal sealed class NoticeKinds
{
    private readonly Dictionary<Type, NoticeKind> byType;

    public NoticeKinds(IEnumerable<Assembly> assemblies)
    {
        byType = assemblies.Distinct().SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && typeof(INotice).IsAssignableFrom(t))
            .ToDictionary(t => t, t => new NoticeKind(t));
        // The settings know a kind by this name: two would be switched off together.
        var twice = byType.Values.GroupBy(k => k.Name).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null) throw new InvalidOperationException($"Two notices are called {twice.Key}: rename one of them.");
        var nameless = string.Join(", ", byType.Values.Where(k => !k.HasName).Select(k => k.Name).Order());
        if (nameless.Length > 0)
            throw new InvalidOperationException($"The settings would show the name of the class; put [Display(Name = \"…\")] on {nameless}.");
    }

    public IEnumerable<NoticeKind> All => byType.Values;

    public NoticeKind Of(Type type) => byType.GetValueOrDefault(type)
        ?? throw new InvalidOperationException($"{type.Name} is in none of the assemblies given to AddLynxfordNotifications.");
}
