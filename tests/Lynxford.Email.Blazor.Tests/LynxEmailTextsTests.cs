using System.Collections;
using System.Globalization;
using System.Resources;

namespace Lynxford.Email.Blazor.Tests;

public class LynxEmailTextsTests
{
    [Fact]
    public void Every_property_has_an_english_text_and_every_text_a_property()
    {
        var texts = new LynxEmailTexts();
        var said = typeof(LynxEmailTexts).GetProperties().Where(p => p.PropertyType == typeof(string))
            .ToDictionary(p => "Lynxford.Email.Blazor." + p.Name, p => (string)p.GetValue(texts)!);
        var english = new ResourceManager("Lynxford.Email.Blazor.Texts", typeof(LynxEmailTexts).Assembly)
            .GetResourceSet(CultureInfo.InvariantCulture, true, true)!
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);

        Assert.NotEmpty(said);
        Assert.Equal(english.OrderBy(t => t.Key), said.OrderBy(t => t.Key));
    }

    [Fact]
    public void A_text_set_at_startup_wins() => Assert.Equal("Закрити", new LynxEmailTexts { Close = "Закрити" }.Close);
}
