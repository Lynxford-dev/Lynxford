using Lynxford.Data;

namespace Lynxford.Email.Demo.Data;

internal sealed class Repair : Entity<Guid>
{
    public required string Bike { get; init; }
}
