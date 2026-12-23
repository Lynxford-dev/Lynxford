namespace Lynxford.Email;

internal static class EmailRecordText
{
    public const int Longest = 2000;
    public const int LongestProviderId = 256;
    public const int LongestAddress = 320;

    public static string? Cut(string? text, int longest = Longest) => text?.Length > longest ? text[..longest] : text;
}
