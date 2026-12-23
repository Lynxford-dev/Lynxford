namespace Lynxford.Email;

internal sealed class LetterCatalog(LetterRegistry registry, LetterRenderer renderer, LetterSender sender) : ILetterCatalog
{
    private static readonly Failure NoSample = Failure.NotFound("There is no such letter.");

    public IReadOnlyList<LetterInfo> Letters => registry.All;

    public async Task<Result<RenderedLetter>> RenderSampleAsync(string key, int sample = 0, CancellationToken ct = default) =>
        registry.Sample(key, sample) is { } letter ? await renderer.RenderAsync(letter, ct) : NoSample;

    public async Task<Result<Guid>> SendSampleAsync(string key, int sample, string address, CancellationToken ct = default) =>
        registry.Sample(key, sample) is { } letter ? await sender.SendNowAsync(address, letter, ct) : NoSample;
}
