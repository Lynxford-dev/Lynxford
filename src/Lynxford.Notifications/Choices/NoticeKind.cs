using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Lynxford.Notifications;

// One class of the app that is an INotice, with what stands on it.
internal sealed class NoticeKind(Type type)
{
    private readonly DisplayAttribute? display = type.GetCustomAttribute<DisplayAttribute>();

    public string Name { get; } = type.Name;

    public bool HasName => !string.IsNullOrWhiteSpace(display?.Name);

    public NoticeRulesAttribute Rules { get; } = type.GetCustomAttribute<NoticeRulesAttribute>() ?? new();

    public bool IsShownTo(IEnumerable<NoticeChoice> chosen) => Rules.Always || (Chosen(chosen, Name, NoticeChannel.Site) ?? true);

    public bool IsMailedTo(IEnumerable<NoticeChoice> chosen) => Rules.Email switch
    {
        NoticeEmail.Never => false,
        NoticeEmail.Always => true,
        var usual => (Chosen(chosen, NoticeChoice.AllKinds, NoticeChannel.Email) ?? true)
            && (Chosen(chosen, Name, NoticeChannel.Email) ?? usual == NoticeEmail.On),
    };

    // The names are read at every use: they may come from the app's resources, in the language of the user.
    public NoticeSetting Describe(IReadOnlyCollection<NoticeChoice> chosen) => new(
        Name, display!.GetName()!, display?.GetDescription(), display?.GetGroupName(),
        IsShownTo(chosen), !Rules.Always,
        Rules.Email == NoticeEmail.Always || (Rules.Email != NoticeEmail.Never && (Chosen(chosen, Name, NoticeChannel.Email) ?? Rules.Email == NoticeEmail.On)),
        Rules.Email);

    public bool CanChoose(NoticeChannel channel) =>
        channel == NoticeChannel.Site ? !Rules.Always : Rules.Email is NoticeEmail.Off or NoticeEmail.On;

    private static bool? Chosen(IEnumerable<NoticeChoice> chosen, string kind, NoticeChannel channel) =>
        chosen.FirstOrDefault(c => c.Kind == kind && c.Channel == channel)?.On;
}
