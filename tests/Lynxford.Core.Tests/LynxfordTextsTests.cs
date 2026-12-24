using System.Globalization;
using System.Resources;

namespace Lynxford.Core.Tests;

public class LynxfordTextsTests
{
    private static readonly ResourceManager English = File("English");

    public LynxfordTextsTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        LynxfordTexts.Use(File("AppStrings"));
    }

    [Fact]
    public void The_apps_text_replaces_the_english_one() => Assert.Equal("Own", LynxfordTexts.Say(English, "Lynxford.Known"));

    [Fact]
    public void A_text_the_app_does_not_have_stays_english() => Assert.Equal("New", LynxfordTexts.Say(English, "Lynxford.New"));

    [Fact]
    public void The_users_language_is_read_at_every_use()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");
        Assert.Equal("Своє", LynxfordTexts.Say(English, "Lynxford.Known"));

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("pl");
        Assert.Equal("Own", LynxfordTexts.Say(English, "Lynxford.Known"));
    }

    [Fact]
    public void A_wrong_file_name_throws_at_startup_and_keeps_the_texts()
    {
        Assert.Throws<MissingManifestResourceException>(() => LynxfordTexts.Use(File("Misspelt")));
        Assert.Equal("Own", LynxfordTexts.Say(English, "Lynxford.Known"));
    }

    private static ResourceManager File(string name) => new($"Lynxford.Core.Tests.{name}", typeof(LynxfordTextsTests).Assembly);
}
