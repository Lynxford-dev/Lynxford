using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;

namespace Lynxford.Conventions;

/// <summary>
/// The Lynxford conventions, checked over an app's assembly. Each one is a single line in an architecture test and throws,
/// listing every offender, when the convention is broken. It throws as well when there is nothing to check (a wrong assembly, a
/// misspelt namespace) and when an exception named in <c>except</c> is not needed any more.
/// </summary>
public static partial class LynxfordConventions
{
    private const string AbstractValidator = "FluentValidation.AbstractValidator`1";
    private const string DbContext = "Microsoft.EntityFrameworkCore.DbContext";
    private const string DbSet = "Microsoft.EntityFrameworkCore.DbSet`1";
    private const string DbContextFactory = "Microsoft.EntityFrameworkCore.IDbContextFactory`1";
    private const string ComponentBase = "Microsoft.AspNetCore.Components.ComponentBase";
    private const string InjectAttribute = "Microsoft.AspNetCore.Components.InjectAttribute";
    private static readonly string[] Messages =
        ["Mediator.ICommand`1", "Mediator.ICommand", "Mediator.IQuery`1", "Mediator.IRequest`1", "Mediator.IRequest",
        "Mediator.IStreamCommand`1", "Mediator.IStreamQuery`1", "Mediator.IStreamRequest`1"];
    private static readonly string[] Operations = [WriteOperation, "Lynxford.Operations.IReadOperation`1"];
    private static readonly string[] Handlers =
    [
        "Mediator.ICommandHandler`2", "Mediator.ICommandHandler`1", "Mediator.IQueryHandler`2",
        "Mediator.IRequestHandler`2", "Mediator.IRequestHandler`1",
    ];
    private const string WriteOperation = "Lynxford.Operations.IOperation`1";
    private const string DomainEvent = "Lynxford.Data.IDomainEvent";
    private const string Entity = "Lynxford.Data.IEntity`1";
    private const string DomainEventHandler = "Lynxford.Data.IDomainEventHandler`1";

    /// <summary>
    /// Every operation that changes something and has something to check has a FluentValidation <c>AbstractValidator</c> or
    /// data rules of its own. What counts is that it implements <c>IOperation</c>, not its name. A text, a number, a date, a list or
    /// a class inside it is something to check; ids, flags, enums and bytes are not. <paramref name="except"/> names
    /// those that need none, or were written before the convention.
    /// </summary>
    public static void EveryRequestHasAValidator(Assembly assembly, params string[] except)
    {
        var types = assembly.GetTypes();
        NeedsSomething(types.Any(t => Implements(t, [WriteOperation])), assembly.GetName().Name!, "IOperation");
        // A validator may derive from AbstractValidator through a base of the app's own.
        var validated = types
            .SelectMany(BaseTypes)
            .Where(b => b.IsGenericType && b.GetGenericTypeDefinition().FullName == AbstractValidator)
            .Select(b => b.GetGenericArguments()[0])
            .ToHashSet();

        var missing = types
            .Where(t => !t.IsAbstract && Implements(t, [WriteOperation]) && HasInput(t) && !validated.Contains(t))
            .Select(t => t.Name);

        Report(missing, "These operations have something to check and no validator (an AbstractValidator<T> or DataRules<T>)", except);
    }

    /// <summary>
    /// No public method of a service returns an entity of <paramref name="dbContextType"/> — even wrapped in a Task, a
    /// Result or a list — or an <c>IQueryable</c>: the UI gets finished DTOs. A service is any class that takes a
    /// <c>DbContext</c> or an <c>IDbContextFactory</c> in its constructor, whatever it is called.
    /// <paramref name="except"/> names methods as <c>Type.Method</c>.
    /// </summary>
    public static void ServicesNeverReturnEntities(Assembly assembly, Type dbContextType, params string[] except)
    {
        var entities = Entities(dbContextType);

        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var offenders = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && TakesData(t))
            .SelectMany(t => t.GetMethods(Declared).Where(m => !m.IsSpecialName)
                .Select(m => (Name: $"{t.Name}.{m.Name}", m.ReturnType)))
            .Where(m => MentionsEntity(m.ReturnType, entities))
            .Select(m => m.Name);

        Report(offenders, "These service methods return an entity instead of a DTO", except);
    }

    /// <summary>
    /// No operation answers with an entity of <paramref name="dbContextType"/> — even wrapped in a Result or a list — or
    /// an <c>IQueryable</c>. Unlike <see cref="ServicesNeverReturnEntities"/> it leaves alone the internal helpers that
    /// hand entities to handlers. <paramref name="except"/> names operations written before the convention.
    /// </summary>
    public static void OperationsNeverReturnEntities(Assembly assembly, Type dbContextType, params string[] except)
    {
        var entities = Entities(dbContextType);
        NeedsSomething(assembly.GetTypes().Any(t => Implements(t, Operations)), assembly.GetName().Name!, "operations");
        var offenders = assembly.GetTypes()
            .Where(t => !t.IsInterface && t.GetInterfaces().Any(i =>
                i.IsGenericType && Operations.Contains(i.GetGenericTypeDefinition().FullName)
                && MentionsEntity(i.GetGenericArguments()[0], entities)))
            .Select(t => t.Name);

        Report(offenders, "These operations answer with an entity instead of a DTO", except);
    }

    /// <summary>
    /// No Blazor component takes a <c>DbContext</c>: in Blazor Server one would be shared by the whole browser tab.
    /// Components call services; handlers take the operation's context, and services outside of operations <c>IDbContextFactory</c>.
    /// </summary>
    public static void ComponentsDoNotInjectDbContext(Assembly assembly)
    {
        const BindingFlags AllInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        NeedsSomething(assembly.GetTypes().Any(t => DerivesFrom(t, ComponentBase)), assembly.GetName().Name!, "components");
        var offenders = assembly.GetTypes()
            .Where(t => DerivesFrom(t, ComponentBase))
            .Where(t =>
                t.GetProperties(AllInstance).Any(p =>
                    DerivesFrom(p.PropertyType, DbContext) && p.CustomAttributes.Any(a => a.AttributeType.FullName == InjectAttribute))
                || t.GetConstructors().SelectMany(c => c.GetParameters()).Any(p => DerivesFrom(p.ParameterType, DbContext))
                // OwningComponentBase<AppDbContext>: one context for as long as the page is open.
                || BaseTypes(t).Any(b => b.IsGenericType && b.GetGenericArguments().Any(a => DerivesFrom(a, DbContext))))
            .Select(t => t.Name);

        Report(offenders, "These components take a DbContext; inject a service instead");
    }

    /// <summary>
    /// Types in <paramref name="inNamespace"/> take no constructor dependency from <paramref name="forbiddenNamespaces"/>:
    /// business code talks to an outside service through an interface of its own.
    /// </summary>
    public static void DoesNotDependOn(Assembly assembly, string inNamespace, params string[] forbiddenNamespaces)
    {
        NeedsSomething(assembly.GetTypes().Any(t => IsIn(t.Namespace, inNamespace)), assembly.GetName().Name!, $"types in {inNamespace}");
        var offenders = assembly.GetTypes()
            .Where(t => IsIn(t.Namespace, inNamespace))
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters())
                .Where(p => forbiddenNamespaces.Any(n => IsIn(p.ParameterType.Namespace, n)))
                .Select(p => $"{t.Name} takes {p.ParameterType.Name}"))
            .Distinct();

        Report(offenders, $"Types in {inNamespace} depend on {string.Join(", ", forbiddenNamespaces)} directly");
    }

    /// <summary>
    /// Every <c>DbSet</c> of <paramref name="dbContextType"/> holds an <c>IEntity&lt;TId&gt;</c>, so Lynxford can load it by
    /// its key. <paramref name="except"/> names entities written before the convention.
    /// </summary>
    public static void EveryDbSetIsAnEntity(Type dbContextType, params string[] except)
    {
        var offenders = Entities(dbContextType)
            .Where(t => !Implements(t, [Entity]))
            .Select(t => t.Name);

        Report(offenders, "These DbSets hold types that are not an IEntity<TId> (derive from Entity<TId> or implement it)", except);
    }

    /// <summary>
    /// Every mediator message is an <c>IOperation</c> or an <c>IReadOperation</c>: a bare <c>ICommand</c>, <c>IQuery</c>
    /// or <c>IRequest</c> would skip the permission check and validation, and so does every stream. <paramref name="except"/> names messages written
    /// before the convention.
    /// </summary>
    public static void EveryMessageIsAnOperation(Assembly assembly, params string[] except)
    {
        NeedsSomething(assembly.GetTypes().Any(t => !t.IsInterface && Implements(t, Messages)), assembly.GetName().Name!, "mediator messages");
        var offenders = assembly.GetTypes()
            .Where(t => !t.IsInterface && Implements(t, Messages) && !Implements(t, Operations))
            .Select(t => t.Name);

        Report(offenders, "These messages are not an IOperation or an IReadOperation, so they skip the pipeline's checks", except);
    }

    /// <summary>
    /// No mediator handler is public: outside the application nothing can call one past the pipeline.
    /// </summary>
    public static void HandlersAreInternal(Assembly assembly)
    {
        NeedsSomething(assembly.GetTypes().Any(t => Implements(t, Handlers)), assembly.GetName().Name!, "handlers");
        var offenders = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsVisible: true } && Implements(t, Handlers))
            .Select(t => t.Name);

        Report(offenders, "These handlers are public; make them internal so they run only through the pipeline");
    }

    /// <summary>
    /// Every domain event in <paramref name="assemblies"/> has at least one handler there: an event nobody handles is
    /// raised and silently dropped.
    /// </summary>
    public static void EveryDomainEventHasAHandler(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var types = assemblies.SelectMany(a => a.GetTypes()).ToList();
        var handled = types
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition().FullName == DomainEventHandler)
            .Select(i => i.GetGenericArguments()[0])
            .ToHashSet();

        var offenders = types
            .Where(t => t is { IsClass: true, IsAbstract: false } && Implements(t, [DomainEvent]) && !handled.Contains(t))
            .Select(t => t.Name);

        Report(offenders, "These domain events have no handler");
    }

    /// <summary>
    /// Every <c>#pragma warning disable</c> in the C# files under <paramref name="sourceFolder"/> says why on the same
    /// line (<c>// …</c>): a rule switched off without a reason is a rule nobody can review. <c>bin</c>, <c>obj</c>
    /// and files whose first line says <c>&lt;auto-generated</c> (EF migrations, vendored code) are skipped.
    /// </summary>
    public static void SuppressionsSayWhy(string sourceFolder)
    {
        NeedsSomething(Directory.EnumerateFiles(sourceFolder, "*.cs", SearchOption.AllDirectories).Any(), sourceFolder, "C# files");
        var offenders = Directory.EnumerateFiles(sourceFolder, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(sourceFolder, file))
            .Where(file => !file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(d => d is "bin" or "obj"))
            .Where(file => File.ReadLines(Path.Combine(sourceFolder, file)).FirstOrDefault()?.Contains("<auto-generated", StringComparison.Ordinal) != true)
            .SelectMany(file => File.ReadLines(Path.Combine(sourceFolder, file))
                .Select((line, index) => (Line: line, At: $"{file}:{index + 1}")))
            .Where(l => UnexplainedSuppression().IsMatch(l.Line))
            .Select(l => l.At);

        Report(offenders, "These #pragma warning disable lines do not say why; add // and the reason on the same line");
    }

    /// <summary>
    /// The app's file of texts, the one it gives to <c>LynxfordTexts.Use</c>, says everything the Lynxford packages beside the test say:
    /// no key is missing, none is unknown (misspelt, or gone from the packages), and each text has the same <c>{0}</c> as the English
    /// one. It reads the main file, not those of other languages. <paramref name="except"/> names the keys that stay English.
    /// </summary>
    public static void TextsAreTranslated(ResourceManager texts, params string[] except)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var english = Directory.EnumerateFiles(AppContext.BaseDirectory, "Lynxford.*.dll")
            .Select(file => Assembly.Load(Path.GetFileNameWithoutExtension(file)))
            .Where(a => a.GetManifestResourceInfo($"{a.GetName().Name}.Texts.resources") is not null)
            .SelectMany(a => TextsOf(new($"{a.GetName().Name}.Texts", a)))
            .ToDictionary();
        NeedsSomething(english.Count > 0, AppContext.BaseDirectory, "Lynxford packages with texts");
        var own = TextsOf(texts);

        // The app may keep texts of its own in the same file.
        Report(own.Keys.Where(k => k.StartsWith("Lynxford.", StringComparison.Ordinal) && !english.ContainsKey(k)),
            "No Lynxford package has these texts");
        Report(own.Where(t => english.TryGetValue(t.Key, out var original) && !Gaps(t.Value).SetEquals(Gaps(original))).Select(t => t.Key),
            "These texts do not have the same {0} as the English ones");
        Report(english.Keys.Where(k => !own.ContainsKey(k)), "These texts of Lynxford are not translated", except);
    }

    private static Dictionary<string, string> TextsOf(ResourceManager texts) =>
        texts.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true)!
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => e.Value as string ?? "");

    private static HashSet<string> Gaps(string text) => [.. Gap().Matches(text).Select(m => m.Value)];

    [GeneratedRegex(@"\{\d+")]
    private static partial Regex Gap();

    // What a person could have filled in wrong. An id, a flag or an enum comes from the page, and the handler looks the id up anyway.
    private static bool HasInput(Type operation) =>
        operation.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => !IsNumberOfRow(p))
            .Select(p => Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType)
            .Any(t => t != typeof(Guid) && t != typeof(bool) && t != typeof(byte[]) && !t.IsEnum);

    // int Id, long? ClientId.
    private static bool IsNumberOfRow(PropertyInfo property) =>
        property.Name.EndsWith("Id", StringComparison.Ordinal)
        && (Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType) is var type && (type == typeof(int) || type == typeof(long));

    // "#pragma warning disable X" with no "// reason" after it.
    [GeneratedRegex(@"^\s*#pragma\s+warning\s+disable\b(?!.*//\s*\S)")]
    private static partial Regex UnexplainedSuppression();

    // The types of the context's DbSets.
    private static HashSet<Type> Entities(Type dbContextType)
    {
        ArgumentNullException.ThrowIfNull(dbContextType);
        var entities = dbContextType.GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition().FullName == DbSet)
            .Select(p => p.PropertyType.GetGenericArguments()[0])
            .ToHashSet();
        NeedsSomething(entities.Count > 0, dbContextType.Name, "DbSet properties");
        return entities;
    }

    private static bool MentionsEntity(Type type, HashSet<Type> entities) =>
        Mentions(type, t => entities.Contains(t) || typeof(IQueryable).IsAssignableFrom(t));

    // A wrapped type counts too: Task<Result<List<Client>>> mentions Client.
    private static bool Mentions(Type type, Func<Type, bool> wanted) =>
        wanted(type) || (type.IsGenericType && type.GetGenericArguments().Any(a => Mentions(a, wanted)))
        || (type.IsArray && Mentions(type.GetElementType()!, wanted));

    private static bool TakesData(Type type) =>
        type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType).Any(p =>
            DerivesFrom(p, DbContext) || (p.IsGenericType && p.GetGenericTypeDefinition().FullName == DbContextFactory));

    // By name, so the conventions need no reference to Mediator or Lynxford.Data.
    private static bool Implements(Type type, string[] interfaceNames) =>
        type.GetInterfaces().Any(i => interfaceNames.Contains(i.IsGenericType ? i.GetGenericTypeDefinition().FullName : i.FullName));

    private static bool DerivesFrom(Type type, string baseFullName) => BaseTypes(type).Any(t => t.FullName == baseFullName);

    private static IEnumerable<Type> BaseTypes(Type type)
    {
        for (var t = type.BaseType; t is not null; t = t.BaseType)
            yield return t;
    }

    // "MyApp.Clients" holds MyApp.Clients and MyApp.Clients.Import, not MyApp.ClientsArchive.
    private static bool IsIn(string? typeNamespace, string ns) =>
        typeNamespace is not null &&
        (typeNamespace == ns || typeNamespace.StartsWith(ns + ".", StringComparison.Ordinal));

    // A wrong assembly or a misspelt namespace would pass for ever.
    private static void NeedsSomething(bool found, string where, string what)
    {
        if (!found) throw new ConventionException($"There is nothing to check: {where} has no {what}. Is it the right one?");
    }

    private static void Report(IEnumerable<string> offenders, string problem, params string[] except)
    {
        var all = offenders.Distinct().ToList();
        var stale = except.Except(all).ToList();
        if (stale.Count > 0)
            throw new ConventionException($"These exceptions are not needed any more, or are misspelt: {string.Join(", ", stale)}");
        var list = all.Except(except).Order(StringComparer.Ordinal).ToList();
        if (list.Count > 0)
            throw new ConventionException($"{problem}:{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", list)}");
    }
}
