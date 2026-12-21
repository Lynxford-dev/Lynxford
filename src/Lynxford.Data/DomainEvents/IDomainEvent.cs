namespace Lynxford.Data;

/// <summary>Something that happened to an entity, raised where it happens and dispatched by the save.</summary>
public interface IDomainEvent
{
    /// <summary>When the save dispatches it; <see cref="DispatchAt.AfterSave"/> unless the event says otherwise.</summary>
    DispatchAt DispatchAt => DispatchAt.AfterSave;
}
