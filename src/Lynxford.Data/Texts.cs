using System.Resources;

namespace Lynxford.Data;

internal static class Texts
{
    private static readonly ResourceManager English = new("Lynxford.Data.Texts", typeof(Texts).Assembly);

    public static string Say(string key) => LynxfordTexts.Say(English, key);
}
