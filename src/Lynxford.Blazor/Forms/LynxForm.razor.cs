using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>
/// A form that sends one operation. The operation's own validator checks it while the user fills it in, each error is
/// shown under its field, and an error no field owns is shown by <see cref="LynxFormErrors"/>.
/// </summary>
public sealed partial class LynxForm : ComponentBase, IAsyncDisposable
{
    private readonly List<LynxFormField> fields = [];
    private readonly HashSet<LynxFormField> touched = [];
    // What the validator says now, and what the last send answered. A send happens only when the first list is empty.
    private IReadOnlyList<FieldError> requestErrors = [];
    private List<FieldError> serverErrors = [];
    private bool submitted;
    private bool goToFirstError;
    private bool fieldLeft;
    private bool gone;
    private LynxFormField? goTo;
    private LynxFormSection? revealed;
    private int check;
    private IJSObjectReference? module;

    [CascadingParameter] private LynxDialogHandle? Dialog { get; set; }
    [Inject] private SafeSender Sender { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;
    [Inject] private LynxTexts Texts { get; set; } = default!;
    [Inject] private LynxDialogs Dialogs { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>Builds the operation from what is typed now. Called on every check, so it only builds.</summary>
    [Parameter, EditorRequired] public Func<IMessage> Operation { get; set; } = default!;

    /// <summary>The operation succeeded after the user submitted the form.</summary>
    [Parameter] public EventCallback<Result> OnSaved { get; set; }

    /// <summary>
    /// Someone else changed the record: load it again, row version included, and leave what the user typed alone.
    /// The form then asks in a dialog whose version to keep. Goes together with <see cref="Reset"/>; without both, a conflict is
    /// shown as any other failure.
    /// </summary>
    [Parameter] public Func<Task>? Reload { get; set; }

    /// <summary>The user chose the saved version: fill the fields from the reloaded record.</summary>
    [Parameter] public EventCallback Reset { get; set; }

    /// <summary>The fields, <see cref="LynxFormErrors"/> and <see cref="LynxSubmit"/>, in the page's own layout.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    internal event Action? Changed;

    internal bool Saving { get; private set; }

    /// <summary>The user has not yet said whose version to keep; nothing is saved until then.</summary>
    internal bool InConflict { get; private set; }

    /// <summary>The fields to correct, once the user has tried to save.</summary>
    internal IEnumerable<LynxFormField> FieldsToCorrect => submitted ? fields.Where(f => f.Error is not null) : [];

    /// <summary>What no field on the page can show.</summary>
    internal IEnumerable<string> OtherErrors =>
        AllErrors.Where(e => !fields.Exists(f => f.Path == e.Field)).Select(e => e.Message).Distinct();

    private IEnumerable<FieldError> AllErrors => (submitted ? requestErrors : []).Concat(serverErrors);

    /// <summary>
    /// Checks and sends the operation without <see cref="OnSaved"/>: for a button that saves and then goes on. The
    /// operation's own result (<c>is Result&lt;Guid&gt; saved</c>); null when nothing was saved: there is something to
    /// correct, or a save is already running.
    /// </summary>
    public async Task<Result?> SaveAsync()
    {
        if (Saving) return null;
        // Still undecided from the last time: without an answer this save would silently replace the other person's version.
        if (!InConflict && await SendAsync() is { } saved) return saved;
        return InConflict && !gone ? await AskWhoseAsync() : null;
    }

    private async Task<Result?> AskWhoseAsync()
    {
        switch (await Dialogs.ShowAsync<LynxConflictDialog, ConflictAnswer>())
        {
            case ConflictAnswer.Mine:
                InConflict = false;
                return await SaveAsync();
            case ConflictAnswer.Theirs:
                await TakeFreshAsync();
                return null;
            default:
                return null;
        }
    }

    private async Task<Result?> SendAsync()
    {
        submitted = true;
        SetSaving(true);
        serverErrors = [];
        Notify();
        try
        {
            foreach (var field in fields.ToArray()) await field.FinishAsync();
            if (await BuildAsync() is not { } operation) return null;
            if ((await CheckAsync(operation)).Count == 0 && !fields.Exists(f => f.Unreadable is not null))
            {
                var result = await Sender.SendAsync(operation);
                if (result.IsSuccess)
                {
                    submitted = false;
                    touched.Clear();
                    return result;
                }
                await ShowAsync(result.Failure);
            }
            goToFirstError = fields.Exists(f => f.Error is not null);
            return null;
        }
        finally
        {
            SetSaving(false);
            Notify();
        }
    }

    internal void Add(LynxFormField field) => fields.Add(field);

    internal void Remove(LynxFormField field)
    {
        fields.Remove(field);
        touched.Remove(field);
        if (gone || (requestErrors.Count == 0 && serverErrors.Count == 0)) return;
        // The rows below a removed one move up: what the server said about the list by number is about other rows now.
        var list = field.Path[..(field.Path.LastIndexOf('[') + 1)];
        if (list.Length > 0) serverErrors.RemoveAll(e => e.Field.StartsWith(list, StringComparison.Ordinal));
        // Checked after the render: a row takes several fields with it, and the others learn their new places first.
        fieldLeft = true;
        StateHasChanged();
    }

    internal string? ErrorOf(LynxFormField field) =>
        (submitted || touched.Contains(field) ? requestErrors.Concat(serverErrors) : serverErrors)
        .FirstOrDefault(e => e.Field == field.Path)?.Message;

    /// <summary>The user changed a field: what the server said about it is out of date, the validator speaks again.</summary>
    internal async Task FieldChangedAsync(LynxFormField field)
    {
        touched.Add(field);
        serverErrors.RemoveAll(e => e.Field == field.Path);
        await CheckAgainAsync();
    }

    private async Task CheckAgainAsync()
    {
        if (await BuildAsync() is { } operation) await CheckAsync(operation);
        Notify();
    }

    // Null when the page's own code threw; the user has been told.
    private async Task<IMessage?> BuildAsync()
    {
        IMessage? operation = null;
        await Guard.RunAsync(() =>
        {
            operation = Operation();
            return Task.CompletedTask;
        }, nameof(Operation));
        return operation;
    }

    /// <summary>A field has something else to say about itself: the list of fields to correct shows it too.</summary>
    internal void Tell() => Notify();

    internal void GoTo(LynxFormField field)
    {
        goTo = field;
        StateHasChanged();
    }

    private async Task TakeFreshAsync()
    {
        if (!await Guard.RunAsync(Reset.InvokeAsync, nameof(Reset))) return;
        fields.ForEach(f => f.Forget());
        InConflict = false;
        submitted = false;
        touched.Clear();
        requestErrors = [];
        Notify();
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Reload is null == Reset.HasDelegate)
            throw new InvalidOperationException($"{nameof(LynxForm)} needs {nameof(Reload)} and {nameof(Reset)} together, or neither.");
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (fieldLeft)
        {
            fieldLeft = false;
            await CheckAgainAsync();
        }
        if (goToFirstError)
        {
            goToFirstError = false;
            var ids = fields.Where(f => f.Error is not null).Select(f => f.Id).ToArray();
            var id = await (await ModuleAsync()).InvokeAsync<string?>("first", [ids]);
            goTo = fields.Find(f => f.Id == id);
        }
        if (goTo is not { } field) return;
        if (field.Section?.Closed is { } section && revealed != section)
        {
            // Asked once: opening renders the form again, and that render comes back here with the field in sight.
            revealed = section;
            await Guard.RunAsync(section.OnReveal.InvokeAsync, nameof(section.OnReveal));
            StateHasChanged();
            return;
        }
        goTo = null;
        revealed = null;
        await (await ModuleAsync()).InvokeVoidAsync("show", field.Id);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        gone = true;
        try
        {
            if (module is not null) await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The tab is gone, and the module with it.
        }
    }

    private async Task SubmitAsync()
    {
        // The user has left the page meanwhile: its OnSaved would take them somewhere else.
        if (await SaveAsync() is not { } saved || gone) return;
        // The page may still load its list or clear the form: a click now would send the same once more. The dialog around may
        // close, though, the work is done.
        Saving = true;
        Notify();
        try
        {
            await Guard.RunAsync(() => OnSaved.InvokeAsync(saved), nameof(OnSaved), Texts.SavedButBroken);
        }
        finally
        {
            Saving = false;
            Notify();
        }
    }

    private async Task ShowAsync(Failure failure)
    {
        if (failure.Code == FailureCodes.Concurrency && Reload is not null)
        {
            // Not reloaded, not in conflict: the next save asks the server again and meets the same conflict.
            InConflict = await Guard.RunAsync(Reload, nameof(Reload));
            return;
        }
        serverErrors = [.. Told(failure)];
    }

    private static IReadOnlyList<FieldError> Told(Failure failure) =>
        failure.Errors.Count > 0 ? failure.Errors : [new FieldError("", failure.Message)];

    private async Task<IReadOnlyList<FieldError>> CheckAsync(IMessage operation)
    {
        var mine = ++check;
        var found = await Sender.CheckAsync(operation) is not { } wrong ? [] : Told(wrong);
        // A check of what was typed earlier may end after the check of what is typed now.
        if (mine == check) requestErrors = found;
        return found;
    }

    private void SetSaving(bool saving)
    {
        Saving = saving;
        if (Dialog is not null) Dialog.Saving = saving;
    }

    private void Notify()
    {
        Changed?.Invoke();
        StateHasChanged();
    }

    private async Task<IJSObjectReference> ModuleAsync() =>
        module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./_content/Lynxford.Blazor/Forms/LynxForm.razor.js");
}
