using System.Collections;
using System.Globalization;
using System.Resources;

namespace Lynxford.Timings.Blazor.Tests;

public class LynxTimingsTextsTests
{
    [Fact]
    public void Every_property_has_an_english_text_and_every_text_a_property()
    {
        var texts = new LynxTimingsTexts();
        var said = typeof(LynxTimingsTexts).GetProperties().Where(p => p.PropertyType == typeof(string))
            .ToDictionary(p => "Lynxford.Timings.Blazor." + p.Name, p => (string)p.GetValue(texts)!);
        var english = new ResourceManager("Lynxford.Timings.Blazor.Texts", typeof(LynxTimingsTexts).Assembly)
            .GetResourceSet(CultureInfo.InvariantCulture, true, true)!
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);

        Assert.NotEmpty(said);
        Assert.Equal(english.OrderBy(t => t.Key), said.OrderBy(t => t.Key));
    }

    [Fact]
    public void A_text_set_at_startup_wins() => Assert.Equal("Повільно", new LynxTimingsTexts { Slow = "Повільно" }.Slow);
}
