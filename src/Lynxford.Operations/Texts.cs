using System.Resources;

namespace Lynxford.Operations;

internal static class Texts
{
    private static readonly ResourceManager English = new("Lynxford.Operations.Texts", typeof(Texts).Assembly);

    public static string Say(string key) => LynxfordTexts.Say(English, key);
}
