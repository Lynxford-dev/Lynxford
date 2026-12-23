using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>A sample of a letter, drawn as a real one.</summary>
public sealed record DrawSample(string Key, int Sample)
    : IReadOperation<Result<RenderedLetter>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Samples;
}
