using System.Text.Json;
using System.Text.RegularExpressions;
using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class LynxThemeTests : BunitContext
{
    [Theory]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#fff;} body{display:none")]
    [InlineData("#ffffff\n")]
    [InlineData("")]
    public void What_is_not_a_colour_does_not_get_into_the_page(string text)
    {
        Assert.False(LynxTheme.IsColor(text));
        Assert.Throws<ArgumentException>(() => LynxTheme.Light with { Accent = text });
    }

    [Theory]
    [InlineData("#ffd400", "#000000")]
    [InlineData("#fd0", "#000000")]
    [InlineData("#1d5fa8", "#ffffff")]
    public void The_text_on_the_accent_is_the_one_that_reads_better(string accent, string on) =>
        Assert.Contains($"--lynx-on-accent:{on};", (LynxTheme.Light with { Accent = accent }).Css, StringComparison.Ordinal);

    [Fact]
    public void The_light_theme_is_the_one_of_the_stylesheet()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lynx.css"));
        var root = Regex.Match(css, @":root \{(.*?)\n\}", RegexOptions.Singleline).Groups[1].Value;

        foreach (var (name, value) in LynxTheme.Light.Variables)
            Assert.Contains($"--lynx-{name}: {value};", root, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_rule_of_the_stylesheet_is_one_class_strong()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lynx.css"));
        css = Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);
        // Neither :where() with all that is in it nor the name of a pseudo-element makes a rule stronger here.
        css = Regex.Replace(css, @":where\((?>[^()]+|\((?<open>)|\)(?<-open>))*(?(open)(?!))\)|::[\w-]+(\([^)]*\))?", "");
        var selectors = Regex.Matches(css, @"(?<=^|[{};])[^{};]+(?=\{)").SelectMany(m => m.Value.Split(',')).Select(s => s.Trim())
            .Where(s => s.StartsWith('.')).ToList();

        Assert.True(selectors.Count > 100);
        Assert.DoesNotContain(selectors, s => Regex.Count(s, @"[.:\[]") > 1 || Regex.IsMatch(s, @"[ >+~][a-z]"));
    }

    [Fact]
    public void A_users_theme_can_be_kept_as_json()
    {
        var theme = LynxTheme.Dark with { Accent = "#7a3ea8", Radius = 14 };
        Assert.Equal(theme, JsonSerializer.Deserialize<LynxTheme>(JsonSerializer.Serialize(theme)));
    }

    [Fact]
    public void Another_theme_is_handed_to_the_script_and_the_page_ends_up_with_it()
    {
        var js = JSInterop.SetupModule("./_content/Lynxford.Blazor/lynx-theme.js");
        js.SetupVoid("change", _ => true).SetVoidResult();
        var page = Render<LynxThemeProvider>(p => p.Add(x => x.Theme, LynxTheme.Light));
        Assert.Empty(js.Invocations);

        page.Render(p => p.Add(x => x.Theme, LynxTheme.Dark));

        Assert.Equal(LynxTheme.Dark.Css, Assert.Single(js.Invocations["change"]).Arguments[1]);
        Assert.Equal(LynxTheme.Dark.Css, page.Find("style").TextContent);
    }
}
