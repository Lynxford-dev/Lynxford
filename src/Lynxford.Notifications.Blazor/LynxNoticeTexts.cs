using System.Resources;
using System.Runtime.CompilerServices;

namespace Lynxford.Notifications.Blazor;

/// <summary>What the components say, set once in <see cref="LynxfordNotificationsBlazorExtensions.AddLynxfordNotificationsBlazor"/>.</summary>
public sealed class LynxNoticeTexts
{
    private static readonly ResourceManager English = new("Lynxford.Notifications.Blazor.Texts", typeof(LynxNoticeTexts).Assembly);

    /// <summary>Over the list, and what a screen reader says on the bell.</summary>
    public string Title { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the bell when something has come; {0} is how many.</summary>
    public string New { get => field ?? Say(); set; }

    /// <summary>In an empty list.</summary>
    public string None { get => field ?? Say(); set; }

    /// <summary>In an empty list of what is unread.</summary>
    public string NoneUnread { get => field ?? Say(); set; }

    /// <summary>The button that closes a shared notice for everybody it was sent to.</summary>
    public string Confirm { get => field ?? Say(); set; }

    /// <summary>What that button does, shown under the pointer.</summary>
    public string ConfirmHelp { get => field ?? Say(); set; }

    /// <summary>Marks one notice as read.</summary>
    public string Read { get => field ?? Say(); set; }

    /// <summary>Marks everything as read but the shared ones.</summary>
    public string ReadAll { get => field ?? Say(); set; }

    /// <summary>The same where only what is unread is shown: it leaves the list, and stays among all.</summary>
    public string Clear { get => field ?? Say(); set; }

    /// <summary>Opens everything, read or not.</summary>
    public string All { get => field ?? Say(); set; }

    /// <summary>Shows older ones.</summary>
    public string More { get => field ?? Say(); set; }

    /// <summary>The switch for all letters.</summary>
    public string Letters { get => field ?? Say(); set; }

    /// <summary>Under it.</summary>
    public string LettersHelp { get => field ?? Say(); set; }

    /// <summary>The column of what is shown on the site.</summary>
    public string OnSite { get => field ?? Say(); set; }

    /// <summary>The column of what is sent as a letter.</summary>
    public string ByEmail { get => field ?? Say(); set; }

    /// <summary>In place of a switch that cannot be switched off.</summary>
    public string Always { get => field ?? Say(); set; }

    /// <summary>Over the kinds that belong to no group.</summary>
    public string Other { get => field ?? Say(); set; }

    // The property's name is the end of its key.
    internal static string Say([CallerMemberName] string name = "") => LynxfordTexts.Say(English, "Lynxford.Notifications.Blazor." + name);
}
