using System.Resources;

namespace Lynxford.Email;

internal static class Texts
{
    private static readonly ResourceManager English = new("Lynxford.Email.Texts", typeof(Texts).Assembly);

    public static string Say(string key) => LynxfordTexts.Say(English, key);
}
