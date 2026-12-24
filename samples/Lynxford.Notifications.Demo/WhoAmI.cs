using Microsoft.AspNetCore.Components;

namespace Lynxford.Notifications.Demo;

// Instead of signing in: ?as=ira in the address, one person for each tab. Read once, so the links inside the demo need not carry it.
internal sealed class WhoAmI(NavigationManager navigation)
{
    public Person Person { get; } = Person.All.FirstOrDefault(p => navigation.Uri.Contains($"as={p.Key}", StringComparison.Ordinal)) ?? Person.All[0];
}
