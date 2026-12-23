namespace Lynxford.Email;

internal static class EmailRecordText
{
    public const int Longest = 2000;

    public static string? Cut(string? text) => text?.Length > Longest ? text[..Longest] : text;
}
