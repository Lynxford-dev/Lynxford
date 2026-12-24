namespace Lynxford.Email.Blazor;

/// <summary>What the pages say, set once in <see cref="LynxfordEmailBlazorExtensions.AddLynxfordEmailBlazor"/>.</summary>
public sealed class LynxEmailTexts
{
    /// <summary>The time zone the journal shows times in; by default that of <c>LynxTexts</c>, or else the server's.</summary>
    public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>Over the letters that belong to no group.</summary>
    public string Other { get; set; } = "Other";

    /// <summary>Before the number of a sample, when a letter has several.</summary>
    public string Sample { get; set; } = "Sample";

    /// <summary>Beside the subject line.</summary>
    public string Subject { get; set; } = "Subject";

    /// <summary>Beside the address.</summary>
    public string To { get; set; } = "To";

    /// <summary>The letter as a mail program draws it.</summary>
    public string Letter { get; set; } = "Letter";

    /// <summary>Its plain-text part.</summary>
    public string PlainText { get; set; } = "Plain text";

    /// <summary>The letter on a wide screen.</summary>
    public string Desktop { get; set; } = "Computer";

    /// <summary>The letter on a narrow screen.</summary>
    public string Phone { get; set; } = "Phone";

    /// <summary>What a screen reader says on the switch between the letter and its plain text.</summary>
    public string Part { get; set; } = "Part of the letter";

    /// <summary>What a screen reader says on the switch of the width.</summary>
    public string Screen { get; set; } = "Screen";

    /// <summary>Under a letter that is too large; {0} is its size in KB.</summary>
    public string TooLarge { get; set; } = "{0} KB: Gmail cuts a letter off after about 100 KB.";

    /// <summary>The field for the address a sample goes to.</summary>
    public string SampleAddress { get; set; } = "Address for a sample";

    /// <summary>Sends the sample there.</summary>
    public string SendSample { get; set; } = "Send a sample";

    /// <summary>After it.</summary>
    public string SampleSent { get; set; } = "The sample is on its way. The journal shows how it goes.";

    /// <summary>In the search field of the journal.</summary>
    public string FindAddress { get; set; } = "Find by address";

    /// <summary>The column of times.</summary>
    public string When { get; set; } = "When";

    /// <summary>The column of statuses.</summary>
    public string Status { get; set; } = "Status";

    /// <summary>The column with the number of attempts.</summary>
    public string Attempts { get; set; } = "Attempts";

    /// <summary>Under the journal; {0} is how many letters are found.</summary>
    public string Found { get; set; } = "Letters: {0}";

    /// <summary>Reads the journal again.</summary>
    public string Refresh { get; set; } = "Refresh";

    /// <summary>Sends the same letter once more.</summary>
    public string SendAgain { get; set; } = "Send again";

    /// <summary>After it.</summary>
    public string SentAgain { get; set; } = "The letter is queued again.";

    /// <summary>Closes the letter.</summary>
    public string Close { get; set; } = "Close";

    /// <summary>In place of a letter whose keys are lost.</summary>
    public string Unreadable { get; set; } = "The keys this letter was encrypted with are gone, so its text cannot be shown.";

    /// <summary>In place of a letter whose text is not kept (<see cref="ILetter.KeepContent"/>).</summary>
    public string NotKept { get; set; } = "The text of this letter is not kept, because it lets somebody in. The journal knows only what became of it.";

    /// <summary>The same in a row of the journal.</summary>
    public string NotKeptShort { get; set; } = "Text not kept";

    /// <summary>The same in the gallery, over the sample.</summary>
    public string NotKeptSample { get; set; } = "The journal will not keep the text of this letter.";

    /// <summary>The first stop of the route: the app has handed the letter over.</summary>
    public string RouteQueued { get; set; } = "Written and queued";

    /// <summary>A stop: the mail service did not take the letter; {0} is the number of the attempt.</summary>
    public string RouteFailed { get; set; } = "Attempt {0} failed";

    /// <summary>A stop: the mail service took the letter.</summary>
    public string RouteSent { get; set; } = "Taken by the mail service";

    /// <summary>The stop ahead: when the next attempt is.</summary>
    public string RouteNext { get; set; } = "Next attempt";

    /// <summary>Under the route; {0} is the address the letter really went to.</summary>
    public string Redirected { get; set; } = "Really sent to {0}: this server redirects every letter.";

    /// <summary>Under the route; {0} is the time.</summary>
    public string ValidUntil { get; set; } = "Makes sense until {0}";

    /// <summary>Under the route: this letter repeats an earlier one.</summary>
    public string Repeat { get; set; } = "Sent again by hand";

    /// <summary>Before the mail service's own id.</summary>
    public string ServiceId { get; set; } = "Id at the mail service";

    /// <summary><see cref="EmailStatus.Queued"/>.</summary>
    public string Queued { get; set; } = "On its way";

    /// <summary><see cref="EmailStatus.Sent"/>.</summary>
    public string Sent { get; set; } = "Sent";

    /// <summary><see cref="EmailStatus.Delivered"/>.</summary>
    public string Delivered { get; set; } = "Delivered";

    /// <summary><see cref="EmailStatus.Bounced"/>.</summary>
    public string Bounced { get; set; } = "Bounced";

    /// <summary><see cref="EmailStatus.Failed"/>.</summary>
    public string Failed { get; set; } = "Failed";

    /// <summary><see cref="EmailStatus.Expired"/>.</summary>
    public string Expired { get; set; } = "Too late";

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
}
