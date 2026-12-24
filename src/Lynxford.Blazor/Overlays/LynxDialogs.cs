using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Opens dialogs: <c>if (await Dialogs.ShowAsync&lt;OrderDialog&gt;(new() { { d => d.OrderId, id } })) await ReloadAsync();</c>.
/// A dialog is any component whose markup is a <see cref="LynxDialog"/>. Needs a <see cref="LynxHost"/> in the layout.
/// </summary>
public sealed class LynxDialogs
{
    private readonly List<LynxDialogHandle> open = [];

    internal event Action? Changed;

    // Apart from Changed, whose listeners are counted as hosts.
    internal event Action? OpenChanged;

    internal IReadOnlyList<LynxDialogHandle> Open => open;

    /// <summary>Shows the dialog and waits until it is closed. True when it did its work, false when the user gave up.</summary>
    public async Task<bool> ShowAsync<TDialog>(LynxParameters<TDialog>? parameters = null) where TDialog : IComponent =>
        (await OpenAsync(typeof(TDialog), parameters?.Values)).Done;

    /// <summary>
    /// Shows a dialog that answers with a value (<c>Dialog.Done(link)</c>) and waits for it; default when the user gave up.
    /// </summary>
    public async Task<TValue?> ShowAsync<TDialog, TValue>(LynxParameters<TDialog>? parameters = null) where TDialog : IComponent =>
        (await OpenAsync(typeof(TDialog), parameters?.Values)).Value switch
        {
            null => default,
            TValue value => value,
            // default would mean "the user gave up", and the work done would be lost in silence.
            var other => throw new InvalidOperationException($"{typeof(TDialog).Name} answered with a {other.GetType().Name}, not a {typeof(TValue).Name}."),
        };

    /// <summary>
    /// Asks before an action: <c>if (await Dialogs.ConfirmAsync("Delete the order?", "It cannot be brought back.", "Delete",
    /// danger: true))</c>. True only when the user pressed <paramref name="yes"/>.
    /// </summary>
    /// <param name="title">The question.</param>
    /// <param name="text">What will happen.</param>
    /// <param name="yes">What the button does, in a word: "Delete", not "Yes".</param>
    /// <param name="danger">The button is red, and Enter does not press it by accident.</param>
    public async Task<bool> ConfirmAsync(string title, string text, string yes, bool danger = false) =>
        (await OpenAsync(typeof(LynxConfirmDialog), new()
        {
            [nameof(LynxConfirmDialog.Title)] = title,
            [nameof(LynxConfirmDialog.Text)] = text,
            [nameof(LynxConfirmDialog.Yes)] = yes,
            [nameof(LynxConfirmDialog.Danger)] = danger,
        })).Done;

    internal int Hosts => Changed?.GetInvocationList().Length ?? 0;

    /// <summary>All but those the new page has opened already, while it was being drawn.</summary>
    internal void CloseAll(string? except = null)
    {
        foreach (var dialog in open.Where(d => except is null || d.Path != except).ToArray()) dialog.End();
    }

    internal void Remove(LynxDialogHandle dialog)
    {
        open.Remove(dialog);
        Changed?.Invoke();
        OpenChanged?.Invoke();
    }

    // On a slow connection five clicks arrive one after another: the same dialog is opened once, and only the first click gets
    // its answer. The rest get "the user gave up", or one Yes would delete, or pay, five times.
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The task ends when the user closes the dialog; nothing is blocked meanwhile.")]
    private async Task<DialogOutcome> OpenAsync(Type component, Dictionary<string, object?>? parameters)
    {
        if (Changed is null)
            throw new InvalidOperationException($"There is no <{nameof(LynxHost)} /> to show the dialog in. Put one at the end of the layout.");
        parameters ??= [];
        var dialog = open.Find(d => d.Component == component && Same(d.Parameters, parameters));
        if (dialog is not null)
        {
            await dialog.Closed;
            return new(false, null);
        }
        dialog = new LynxDialogHandle(this, component, parameters);
        open.Add(dialog);
        Changed.Invoke();
        OpenChanged?.Invoke();
        return await dialog.Closed;
    }

    private static bool Same(Dictionary<string, object?> one, Dictionary<string, object?> other) =>
        one.Count == other.Count && one.All(p => other.TryGetValue(p.Key, out var value) && Equals(p.Value, value));
}
