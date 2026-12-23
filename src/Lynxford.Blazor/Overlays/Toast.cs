namespace Lynxford.Blazor;

/// <summary>One message. A class, so that two with the same text are two.</summary>
internal sealed class Toast(string text, LynxTone tone)
{
    public string Text => text;
    public LynxTone Tone => tone;
}
