using Lynxford.Email.Tests.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Email.Tests.Rendering;

public class RenderingTests
{
    [Fact]
    public async Task A_letter_is_drawn_as_a_whole_page_with_its_data()
    {
        var letter = await DrawAsync(Receipt.Samples[0]);

        Assert.Equal("Receipt for Олена", letter.Subject);
        Assert.StartsWith("<!doctype html>", letter.Html, StringComparison.Ordinal);
        Assert.Contains("<strong>Олена</strong>", letter.Html, StringComparison.Ordinal);
        Assert.EndsWith("</html>", letter.Html, StringComparison.Ordinal);
    }

    // The same object is drawn for HTML, for text, and again for the next person: a sample is one object for the whole app.
    [Fact]
    public async Task A_letter_in_one_file_is_drawn_with_its_own_data_as_often_as_needed()
    {
        var drawn = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => DrawAsync(Welcome.Samples[0])));

        Assert.All(drawn, letter => Assert.Contains("Hello, Olena.", letter.Html, StringComparison.Ordinal));
        Assert.All(drawn, letter => Assert.Contains("Hello, Olena.", letter.Text, StringComparison.Ordinal));
        Assert.Contains("Hello, Bob.", (await DrawAsync(new Welcome { Name = "Bob" })).Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task What_a_person_typed_cannot_become_markup()
    {
        var letter = await DrawAsync(new Receipt("<img src=x>", "https://shop.example"));

        Assert.DoesNotContain("<img src=x>", letter.Html, StringComparison.Ordinal);
        Assert.Contains("Hello, <img src=x>.", letter.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_line_break_cannot_get_into_the_subject() =>
        Assert.Equal("Receipt for Bob Bcc: all@example.com", (await DrawAsync(new Receipt("Bob\r\nBcc: all@example.com", "https://x.example"))).Subject);

    [Fact]
    public async Task The_text_part_says_the_same_without_markup() =>
        Assert.Equal(
            """
            The Shop

            Thank you

            Hello, Олена.
            It is paid.

            Bread: 2.50
            Milk: 1.20

            Open the receipt: https://shop.example/r/1?a=1&b=2

            —
            The Shop, Kyiv
            """.ReplaceLineEndings("\n"),
            (await DrawAsync(Receipt.Samples[0])).Text);

    [Fact]
    public async Task A_picture_travels_beside_the_letter_and_is_built_into_the_preview()
    {
        var letter = await DrawAsync(Receipt.Samples[0]);

        Assert.Equal(Receipt.Logo.Id, Assert.Single(letter.Pictures).Id);
        Assert.Contains($"src=\"cid:{Receipt.Logo.Id}\"", letter.MailHtml, StringComparison.Ordinal);
        Assert.Contains("src=\"data:image/png;base64,", letter.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("cid:", letter.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_picture_mail_programs_do_not_show_is_refused() =>
        Assert.Throws<ArgumentException>(() => new LetterPicture([1], "image/svg+xml"));

    [Fact]
    public async Task The_theme_colours_the_blocks()
    {
        var letter = await DrawAsync(Receipt.Samples[0], new LetterTheme { Accent = "#22523a" });

        Assert.Contains("bgcolor=\"#22523a\"", letter.Html, StringComparison.Ordinal);
    }

    private static Task<RenderedLetter> DrawAsync(ILetter letter, LetterTheme? theme = null) =>
        new LetterRenderer(
            new([typeof(Receipt).Assembly]), new() { Theme = theme ?? new() }, new ServiceCollection().BuildServiceProvider(), NullLoggerFactory.Instance)
            .RenderAsync(letter, CancellationToken.None);
}
