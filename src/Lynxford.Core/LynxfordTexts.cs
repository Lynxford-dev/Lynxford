using System.Globalization;
using System.Resources;

namespace Lynxford;

/// <summary>
/// The app's own words, or its language, for what the Lynxford packages say. They are English until the app gives its file:
/// a <c>.resx</c> with the keys it wants to change. The keys are in the <c>Texts.resx</c> of each package.
/// </summary>
public static class LynxfordTexts
{
    private static ResourceManager? app;

    /// <summary>
    /// Call it once at startup. A key the file does not have stays English; <c>LynxfordStrings.uk.resx</c> beside the main file is
    /// chosen by <see cref="CultureInfo.CurrentUICulture"/>. A wrong name of the file throws here.
    /// <c>LynxfordTexts.Use(new ResourceManager("MyApp.LynxfordStrings", typeof(Program).Assembly));</c>
    /// </summary>
    public static void Use(ResourceManager texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        // Reads the main file now: a wrong name would otherwise be found by the first user who gets a refusal.
        texts.GetString("Lynxford", CultureInfo.InvariantCulture);
        app = texts;
    }

    internal static string Say(ResourceManager english, string key) =>
        app?.GetString(key, CultureInfo.CurrentUICulture)
        ?? english.GetString(key, CultureInfo.InvariantCulture)
        ?? throw new InvalidOperationException($"There is no text {key} in {english.BaseName}.");
}
