using System.Collections;
using System.Globalization;
using System.Resources;

namespace Lynxford.Blazor.Tests;

public class LynxTextsTests
{
    [Fact]
    public void Every_property_has_an_english_text_and_every_text_a_property()
    {
        var texts = new LynxTexts();
        var said = typeof(LynxTexts).GetProperties().Where(p => p.PropertyType == typeof(string))
            .ToDictionary(p => "Lynxford.Blazor." + p.Name, p => (string)p.GetValue(texts)!);
        var english = new ResourceManager("Lynxford.Blazor.Texts", typeof(LynxTexts).Assembly)
            .GetResourceSet(CultureInfo.InvariantCulture, true, true)!
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);

        Assert.NotEmpty(said);
        Assert.Equal(english.OrderBy(t => t.Key), said.OrderBy(t => t.Key));
    }

    [Fact]
    public void A_text_set_at_startup_wins() => Assert.Equal("Закрити", new LynxTexts { Close = "Закрити" }.Close);
}
