namespace Lynxford.Operations;

/// <summary>A message that names the permission it needs on its type, so a message without one does not compile.</summary>
public interface IAuthorizedMessage
{
    /// <summary>The permission the caller must have, checked before anything else runs.</summary>
    static abstract string Permission { get; }
}
