namespace Lynxford.Email;

/// <summary>Every letter the app can send, found in its assemblies, and how each one looks.</summary>
public interface ILetterCatalog
{
    /// <summary>All the letters, by group and name.</summary>
    IReadOnlyList<LetterInfo> Letters { get; }

    /// <summary>Draws a sample exactly as a real letter is drawn.</summary>
    /// <param name="key"><see cref="LetterInfo.Key"/>.</param>
    /// <param name="sample">Which one, from 0.</param>
    /// <param name="ct">Cancels the drawing.</param>
    Task<Result<RenderedLetter>> RenderSampleAsync(string key, int sample = 0, CancellationToken ct = default);

    /// <summary>Sends a sample to a real address, to see it in a real mail program. It goes the way every letter goes.</summary>
    /// <param name="key"><see cref="LetterInfo.Key"/>.</param>
    /// <param name="sample">Which one, from 0.</param>
    /// <param name="address">The address.</param>
    /// <param name="ct">Cancels it before it is queued.</param>
    Task<Result<Guid>> SendSampleAsync(string key, int sample, string address, CancellationToken ct = default);
}
