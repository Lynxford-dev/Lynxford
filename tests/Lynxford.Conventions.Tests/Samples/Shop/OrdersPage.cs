using Microsoft.AspNetCore.Components;

namespace Lynxford.Conventions.Tests.Samples.Shop;

internal sealed class OrdersPage : ComponentBase
{
    [Inject]
    public required OrderManager Orders { get; set; }
}
