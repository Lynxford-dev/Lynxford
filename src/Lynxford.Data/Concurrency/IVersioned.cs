namespace Lynxford.Data;

/// <summary>
/// An entity whose edits must not overwrite each other: the database changes <see cref="RowVersion"/> on every insert
/// and update (SQL Server <c>rowversion</c>), and a save made against an older version fails with
/// <see cref="FailureCodes.Concurrency"/>. A form keeps the version it was loaded with and passes it to
/// <c>db.ExpectVersion(entity, version)</c>.
/// </summary>
public interface IVersioned
{
    /// <summary>The row's version, set by the database; empty until the first save.</summary>
    byte[] RowVersion { get; set; }
}
