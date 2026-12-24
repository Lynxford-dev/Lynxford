using System.Resources;

namespace Lynxford.Identity;

internal static class Texts
{
    private static readonly ResourceManager English = new("Lynxford.Identity.Texts", typeof(Texts).Assembly);

    public static string Say(string key) => LynxfordTexts.Say(English, key);
}
