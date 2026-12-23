namespace Lynxford.Blazor;

/// <summary>The popups open now. <see cref="LynxPopup"/> adds itself, <see cref="LynxHost"/> draws them.</summary>
internal sealed class PopupLayer
{
    private readonly List<LynxPopup> open = [];

    public event Action? Changed;

    public IReadOnlyList<LynxPopup> Open => open;

    public void Show(LynxPopup popup)
    {
        if (Changed is null)
            throw new InvalidOperationException($"There is no <{nameof(LynxHost)} /> to show the popup in. Put one at the end of the layout.");
        open.Add(popup);
        Changed.Invoke();
    }

    public void Hide(LynxPopup popup)
    {
        if (open.Remove(popup)) Changed?.Invoke();
    }
}
