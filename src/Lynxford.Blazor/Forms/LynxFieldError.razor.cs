namespace Lynxford.Blazor;

/// <summary>
/// The error of a field that is not a Lynxford component: put it under the app's own picker and name the operation's
/// property, <c>&lt;LynxFieldError For="() => command.AssigneeIds" Label="Assignees" /&gt;</c>.
/// </summary>
public sealed partial class LynxFieldError : LynxFormField;
