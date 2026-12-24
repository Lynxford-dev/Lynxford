using Lynxford.Data;

namespace Lynxford.Notifications;

internal sealed record NoticeSent(NoticeRecord Notice) : IDomainEvent;
