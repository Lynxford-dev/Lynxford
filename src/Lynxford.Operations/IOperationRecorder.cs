namespace Lynxford.Operations;

/// <summary>
/// Is told about every finished operation, whatever the outcome. Register as many as needed, scoped; Lynxford.Timings
/// brings one that keeps the numbers in the app's database.
/// </summary>
public interface IOperationRecorder
{
    /// <summary>
    /// Runs before the caller gets the answer, so it only remembers the call and writes it down later. It must not throw:
    /// the operation is already done.
    /// </summary>
    ValueTask RecordAsync(OperationCall finished);
}
