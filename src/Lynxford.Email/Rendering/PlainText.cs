using System.Net;
using System.Text.RegularExpressions;

namespace Lynxford.Email;

// Makes the text part out of the drawn letter. Not for any HTML: only for our own renderer's, where a < or > in the data is
// always encoded, so a tag is exactly what stands between < and >.
internal static partial class PlainText
{
    public static string From(string html)
    {
        var text = Head().Replace(html, "");
        text = Spaces().Replace(text, " ");
        text = Link().Replace(text, m => m.Groups["text"].Value.Trim() is var words && words != m.Groups["url"].Value
            ? $"{words}: {m.Groups["url"].Value}" : words);
        text = LineEnd().Replace(text, "\n");
        text = WebUtility.HtmlDecode(Tag().Replace(text, ""));
        text = string.Join('\n', text.Split('\n').Select(line => Spaces().Replace(line, " ").Trim()));
        return BlankLines().Replace(text, "\n\n").Trim();
    }

    [GeneratedRegex("<head>.*?</head>", RegexOptions.Singleline)]
    private static partial Regex Head();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex("""<a [^>]*?href="(?<url>[^"]*)"[^>]*>(?<text>.*?)</a>""")]
    private static partial Regex Link();

    [GeneratedRegex("<br ?/?>|</(p|div|tr|h[1-6]|li)>")]
    private static partial Regex LineEnd();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();
}
