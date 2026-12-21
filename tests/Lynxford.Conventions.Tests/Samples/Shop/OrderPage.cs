using Microsoft.AspNetCore.Components;

namespace Lynxford.Conventions.Tests.Samples.Shop;

internal sealed class OrderPage : ComponentBase
{
    [Inject]
    public required ShopContext Db { get; set; }
}
