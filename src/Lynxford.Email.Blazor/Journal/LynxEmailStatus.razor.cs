using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Blazor;

/// <summary>A status of a letter, coloured by how good the news is.</summary>
public sealed partial class LynxEmailStatus : ComponentBase
{
    /// <summary>The status.</summary>
    [Parameter, EditorRequired] public EmailStatus Status { get; set; }
}
