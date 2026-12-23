using Mediator;

namespace Lynxford.Blazor;

/// <summary>
/// Runs an operation that has no form: a delete, a card moved to another column.
/// <c>await Actions.RunAsync(new DeleteOrder(id), "The order is deleted."); await orders.ReloadAsync();</c>
/// </summary>
public sealed class LynxActions
{
    private readonly SafeSender sender;
    private readonly LynxToasts toasts;
    private readonly LynxTexts texts;

    internal LynxActions(SafeSender sender, LynxToasts toasts, LynxTexts texts)
    {
        this.sender = sender;
        this.toasts = toasts;
        this.texts = texts;
    }

    /// <summary>
    /// True when it succeeded. When not, the user has been told why. Reload in both cases: the usual reason for a refusal is
    /// that the data on the page is old.
    /// </summary>
    /// <param name="operation">What to do.</param>
    /// <param name="done">The message on success; none when the page itself shows that it worked.</param>
    public async Task<bool> RunAsync(IMessage operation, string? done = null)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var result = await sender.SendAsync(operation);
        if (!result.IsSuccess)
            toasts.Error(result.Failure.Code == FailureCodes.Concurrency ? texts.ChangedMeanwhile : result.Failure.Message);
        else if (done is not null)
            toasts.Success(done);
        return result.IsSuccess;
    }
}
