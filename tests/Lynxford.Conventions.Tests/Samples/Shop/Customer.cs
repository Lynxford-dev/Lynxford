using Lynxford.Data;

namespace Lynxford.Conventions.Tests.Samples.Shop;

// Keeps EveryDbSetIsAnEntity; Order breaks it.
internal sealed class Customer : Entity<int>
{
    public string Name { get; set; } = "";
}
