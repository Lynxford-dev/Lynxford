namespace Lynxford.Blazor;

internal static class LynxToneExtensions
{
    public static string CssClass(this LynxTone tone) => tone switch
    {
        LynxTone.Success => "lynx-tone--success",
        LynxTone.Warning => "lynx-tone--warning",
        LynxTone.Danger => "lynx-tone--danger",
        _ => "lynx-tone--info",
    };
}
