using System.Text;

namespace Lynxford.Email;

/// <summary>A letter as the recipient gets it.</summary>
public sealed class RenderedLetter
{
    internal RenderedLetter(string subject, string mailHtml, string text, IReadOnlyList<LetterPicture> pictures)
    {
        Subject = subject;
        MailHtml = mailHtml;
        Text = text;
        Pictures = pictures;
    }

    /// <summary>The subject line.</summary>
    public string Subject { get; }

    /// <summary>
    /// The letter as a whole page a browser can show, pictures included. Show it in an <c>iframe sandbox</c>: there the
    /// app's styles cannot reach it, so it looks as it was sent.
    /// </summary>
    public string Html => Pictures.Aggregate(MailHtml, (html, p) => html.Replace(p.MailUrl, p.DataUrl, StringComparison.Ordinal));

    /// <summary>The same letter for a mail program that shows no HTML, and for spam filters that expect this part.</summary>
    public string Text { get; }

    /// <summary>The size of the HTML in bytes. Gmail cuts a letter off after about 102 000.</summary>
    public int Size => Encoding.UTF8.GetByteCount(MailHtml);

    // What is sent: the pictures travel beside it, named by their cid.
    internal string MailHtml { get; }

    internal IReadOnlyList<LetterPicture> Pictures { get; }
}
