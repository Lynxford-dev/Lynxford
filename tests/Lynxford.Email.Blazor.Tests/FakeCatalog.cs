namespace Lynxford.Email.Blazor.Tests;

internal sealed class FakeCatalog : ILetterCatalog
{
    public List<(string Key, int Sample, string Address)> Sent { get; } = [];

    public bool Broken { get; set; }

    public IReadOnlyList<LetterInfo> Letters => Broken ? throw new InvalidOperationException("The catalog is broken") :
        [new("Welcome", "Welcome", "After signing up", "Account", 1, false), new("Bill", "The bill", null, null, 2, true)];

    public Task<Result<RenderedLetter>> RenderSampleAsync(string key, int sample = 0, CancellationToken ct = default) =>
        Task.FromResult(Result.Ok(Letter($"{key} {sample}")));

    public Task<Result<Guid>> SendSampleAsync(string key, int sample, string address, CancellationToken ct = default)
    {
        Sent.Add((key, sample, address));
        return Task.FromResult(Result.Ok(Guid.NewGuid()));
    }

    public static RenderedLetter Letter(string subject, int size = 0) =>
        new(subject, $"<html><head></head><body><a href=\"https://example.com\">{subject}</a>{new string('x', size)}</body></html>", $"{subject} as text", []);
}
