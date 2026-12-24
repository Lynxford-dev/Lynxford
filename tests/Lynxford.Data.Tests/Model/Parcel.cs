namespace Lynxford.Data.Tests.Model;

// Soft-deleted and versioned without audit stamps, with owned values inside owned ones and in a collection.
internal sealed class Parcel : Entity<Guid>, ISoftDelete, IVersioned
{
    public string Title { get; set; } = "";
    public ParcelRoute Route { get; set; } = new();
    public List<ParcelItem> Items { get; } = [];
    public DateTime? DeletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

internal sealed class ParcelRoute
{
    public string From { get; set; } = "";
    public Address To { get; set; } = new();
}

internal sealed class ParcelItem
{
    public string Text { get; set; } = "";
}
