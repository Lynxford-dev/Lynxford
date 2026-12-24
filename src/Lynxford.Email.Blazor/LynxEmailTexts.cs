using System.Resources;
using System.Runtime.CompilerServices;

namespace Lynxford.Email.Blazor;

/// <summary>What the pages say, set once in <see cref="LynxfordEmailBlazorExtensions.AddLynxfordEmailBlazor"/>.</summary>
public sealed class LynxEmailTexts
{
    private static readonly ResourceManager English = new("Lynxford.Email.Blazor.Texts", typeof(LynxEmailTexts).Assembly);

    /// <summary>The time zone the journal shows times in; by default that of <c>LynxTexts</c>, or else the server's.</summary>
    public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>Over the letters that belong to no group.</summary>
    public string Other { get => field ?? Say(); set; }

    /// <summary>Before the number of a sample, when a letter has several.</summary>
    public string Sample { get => field ?? Say(); set; }

    /// <summary>Beside the subject line.</summary>
    public string Subject { get => field ?? Say(); set; }

    /// <summary>Beside the address.</summary>
    public string To { get => field ?? Say(); set; }

    /// <summary>The letter as a mail program draws it.</summary>
    public string Letter { get => field ?? Say(); set; }

    /// <summary>Its plain-text part.</summary>
    public string PlainText { get => field ?? Say(); set; }

    /// <summary>The letter on a wide screen.</summary>
    public string Desktop { get => field ?? Say(); set; }

    /// <summary>The letter on a narrow screen.</summary>
    public string Phone { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the switch between the letter and its plain text.</summary>
    public string Part { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the switch of the width.</summary>
    public string Screen { get => field ?? Say(); set; }

    /// <summary>Under a letter that is too large; {0} is its size in KB.</summary>
    public string TooLarge { get => field ?? Say(); set; }

    /// <summary>The field for the address a sample goes to.</summary>
    public string SampleAddress { get => field ?? Say(); set; }

    /// <summary>Sends the sample there.</summary>
    public string SendSample { get => field ?? Say(); set; }

    /// <summary>After it.</summary>
    public string SampleSent { get => field ?? Say(); set; }

    /// <summary>In the search field of the journal.</summary>
    public string FindAddress { get => field ?? Say(); set; }

    /// <summary>The column of times.</summary>
    public string When { get => field ?? Say(); set; }

    /// <summary>The column of statuses.</summary>
    public string Status { get => field ?? Say(); set; }

    /// <summary>The column with the number of attempts.</summary>
    public string Attempts { get => field ?? Say(); set; }

    /// <summary>Under the journal; {0} is how many letters are found.</summary>
    public string Found { get => field ?? Say(); set; }

    /// <summary>Reads the journal again.</summary>
    public string Refresh { get => field ?? Say(); set; }

    /// <summary>Sends the same letter once more.</summary>
    public string SendAgain { get => field ?? Say(); set; }

    /// <summary>After it.</summary>
    public string SentAgain { get => field ?? Say(); set; }

    /// <summary>Closes the letter.</summary>
    public string Close { get => field ?? Say(); set; }

    /// <summary>In place of a letter whose keys are lost.</summary>
    public string Unreadable { get => field ?? Say(); set; }

    /// <summary>In place of a letter whose text is not kept (<see cref="ILetter.KeepContent"/>).</summary>
    public string NotKept { get => field ?? Say(); set; }

    /// <summary>The same in a row of the journal.</summary>
    public string NotKeptShort { get => field ?? Say(); set; }

    /// <summary>The same in the gallery, over the sample.</summary>
    public string NotKeptSample { get => field ?? Say(); set; }

    /// <summary>The first stop of the route: the app has handed the letter over.</summary>
    public string RouteQueued { get => field ?? Say(); set; }

    /// <summary>A stop: the mail service did not take the letter; {0} is the number of the attempt.</summary>
    public string RouteFailed { get => field ?? Say(); set; }

    /// <summary>A stop: the mail service took the letter.</summary>
    public string RouteSent { get => field ?? Say(); set; }

    /// <summary>The stop ahead: when the next attempt is.</summary>
    public string RouteNext { get => field ?? Say(); set; }

    /// <summary>Under the route; {0} is the address the letter really went to.</summary>
    public string Redirected { get => field ?? Say(); set; }

    /// <summary>Under the route; {0} is the time.</summary>
    public string ValidUntil { get => field ?? Say(); set; }

    /// <summary>Under the route: this letter repeats an earlier one.</summary>
    public string Repeat { get => field ?? Say(); set; }

    /// <summary>Before the mail service's own id.</summary>
    public string ServiceId { get => field ?? Say(); set; }

    /// <summary><see cref="EmailStatus.Queued"/>.</summary>
    public string Queued { get => field ?? Say(); set; }

    /// <summary><see cref="EmailStatus.Sent"/>.</summary>
    public string Sent { get => field ?? Say(); set; }

    /// <summary><see cref="EmailStatus.Delivered"/>.</summary>
    public string Delivered { get => field ?? Say(); set; }

    /// <summary><see cref="EmailStatus.Bounced"/>.</summary>
    public string Bounced { get => field ?? Say(); set; }

    /// <summary><see cref="EmailStatus.Failed"/>.</summary>
    public string Failed { get => field ?? Say(); set; }

    /// <summary><see cref="EmailStatus.Expired"/>.</summary>
    public string Expired { get => field ?? Say(); set; }

    internal string Of(EmailStatus status) => status switch
    {
        EmailStatus.Queued => Queued,
        EmailStatus.Sent => Sent,
        EmailStatus.Delivered => Delivered,
        EmailStatus.Bounced => Bounced,
        EmailStatus.Failed => Failed,
        _ => Expired,
    };

    internal DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone ?? TimeZoneInfo.Local);

    // The property's name is the end of its key.
    private static string Say([CallerMemberName] string name = "") => LynxfordTexts.Say(English, "Lynxford.Email.Blazor." + name);
}
