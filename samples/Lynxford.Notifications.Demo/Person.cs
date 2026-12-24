namespace Lynxford.Notifications.Demo;

internal sealed record Person(Guid Id, string Key, string Name, bool IsManager)
{
    public static readonly IReadOnlyList<Person> All =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "olha", "Olha, manager", true),
        new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "petro", "Petro, manager", true),
        new(Guid.Parse("33333333-3333-3333-3333-333333333333"), "ira", "Ira, accountant", false),
    ];
}
