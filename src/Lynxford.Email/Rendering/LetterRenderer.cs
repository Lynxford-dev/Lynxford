using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace Lynxford.Email;

// Draws a letter's .razor into text with .NET's own HtmlRenderer: no browser, no request, no MVC.
internal sealed class LetterRenderer(LetterRegistry registry, LynxfordEmailOptions options, IServiceProvider services, ILoggerFactory loggers)
{
    public async Task<RenderedLetter> RenderAsync(ILetter letter, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var view = registry.ViewOf(letter);
        var pictures = new LetterPictures();
        await using var renderer = new HtmlRenderer(new ReadableText(services), loggers);
        var html = await DrawAsync(LetterFormat.Html);
        var text = await DrawAsync(LetterFormat.Text);
        // A line break in a subject would start a new header of the letter.
        return new(letter.Subject.ReplaceLineEndings(" "), html.Trim(), PlainText.From(text), pictures.All);

        Task<string> DrawAsync(LetterFormat format) => renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<LetterRoot>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(LetterRoot.Letter)] = letter,
                [nameof(LetterRoot.View)] = view,
                [nameof(LetterRoot.Theme)] = options.Theme,
                [nameof(LetterRoot.Format)] = format,
                [nameof(LetterRoot.Pictures)] = pictures,
            }));
            return root.ToHtmlString();
        });
    }

    // By default every letter outside of ASCII becomes a code: "О" is "&#x41E;", eight bytes instead of two, and Gmail cuts
    // a letter off at 102 KB. This encoder leaves them alone and still encodes < > & and quotes.
    private sealed class ReadableText(IServiceProvider services) : IServiceProvider
    {
        private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

        public object? GetService(Type serviceType) =>
            serviceType == typeof(HtmlEncoder) ? Encoder : services.GetService(serviceType);
    }
}
