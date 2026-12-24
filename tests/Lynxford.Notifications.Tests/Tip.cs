using System.ComponentModel.DataAnnotations;

namespace Lynxford.Notifications.Tests;

[Display(Name = "A tip")]
internal sealed record Tip(string Title, string? Text = null, string? Link = null, string? Key = null) : INotice;
