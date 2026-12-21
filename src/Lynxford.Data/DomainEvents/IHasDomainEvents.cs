namespace Lynxford.Data;

/// <summary>
/// An entity that raises domain events: <c>client.DomainEvents.Add(new ClientSaved(client.Id))</c>. The save
/// dispatches them and empties the collection; <c>ApplyLynxfordConventions</c> keeps it out of the model.
/// </summary>
public interface IHasDomainEvents
{
    /// <summary>The events raised since the last save.</summary>
    ICollection<IDomainEvent> DomainEvents { get; }
}
