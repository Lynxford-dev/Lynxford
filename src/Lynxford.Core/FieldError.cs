namespace Lynxford;

/// <summary>One broken rule of a request: the field it belongs to and what to tell the user.</summary>
/// <param name="Field">The request property, as a path when nested: <c>Name</c>, <c>Contacts[1].Email</c>.</param>
/// <param name="Message">Text for the user.</param>
public sealed record FieldError(string Field, string Message);
