namespace Lynxford.Conventions;

/// <summary>
/// Assertions about a <see cref="Result"/>, for any test framework. Each gives back what the next line of the test needs,
/// so no test writes <c>result.Failure!</c>.
/// </summary>
public static class ResultAssertions
{
    /// <summary>Fails the test unless the result is a success.</summary>
    public static void ShouldSucceed(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (!result.IsSuccess)
            throw new ConventionException($"Expected a success, got {Describe(result.Failure)}");
    }

    /// <summary>Fails the test unless the result is a success; gives its value.</summary>
    public static T ShouldSucceed<T>(this Result<T> result)
    {
        ShouldSucceed((Result)result);
        return result.Value!;
    }

    /// <summary>
    /// Fails the test unless the result is a failure of this kind, and with this code when one is given; gives the failure,
    /// to check its message or fields.
    /// </summary>
    public static Failure ShouldFail(this Result result, FailureKind kind, string? code = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        var expected = code is null ? $"{kind}" : $"{kind} ({code})";
        if (result.IsSuccess)
            throw new ConventionException($"Expected {expected}, got a success.");
        if (result.Failure.Kind != kind || (code is not null && result.Failure.Code != code))
            throw new ConventionException($"Expected {expected}, got {Describe(result.Failure)}");
        return result.Failure;
    }

    private static string Describe(Failure failure) => $"{failure.Kind} ({failure.Code}): {failure.Message}";
}
