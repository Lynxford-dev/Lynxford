namespace Lynxford.Data;

/// <summary>When a domain event is dispatched relative to the save that carries it.</summary>
public enum DispatchAt
{
    /// <summary>
    /// Once the data is committed: right after the save, or when the open transaction commits; a rollback drops it.
    /// A failing handler is logged and the save stands.
    /// </summary>
    AfterSave,

    /// <summary>
    /// Inside the save, before anything is written. The handler's changes are saved with the rest; if it fails, nothing
    /// is saved.
    /// </summary>
    BeforeSave,
}
