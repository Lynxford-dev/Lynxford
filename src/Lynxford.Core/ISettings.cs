namespace Lynxford;

/// <summary>
/// A class filled from the app's configuration. It also implements an interface of its own, and that is what the code
/// asks for, so a test can give any values: <c>sealed class TaxSettings : ISettings, ITaxSettings</c>. Lynxford.Operations'
/// <c>InstallServices</c> finds it, checks it when the app starts and registers it by its interface.
/// </summary>
public interface ISettings
{
    /// <summary>The section of the configuration it is read from: <c>public static string Section => "Tax";</c>.</summary>
    static abstract string Section { get; }
}
