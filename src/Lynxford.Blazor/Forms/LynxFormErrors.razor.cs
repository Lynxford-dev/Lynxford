namespace Lynxford.Blazor;

/// <summary>
/// What the form says as a whole: errors no field owns, the names of the fields to correct (a click goes to the field),
/// and the question after a conflict. Put it next to <see cref="LynxSubmit"/>; without it those are not shown.
/// </summary>
public sealed partial class LynxFormErrors : LynxFormPart;
