using EmailMarketing.EntityFrameworkCore;

namespace EmailMarketing.Web.ViewModels;

public sealed record MailingStatusListViewModel(
    IReadOnlyList<MailingStatusItemViewModel> Items,
    int TotalCount,
    int ActiveCount);

public sealed record MailingStatusItemViewModel(
    Guid Id,
    string Status,
    string StatusLabel,
    string StatusClass,
    string ScheduledAt,
    string StartedAt,
    string CompletedAt,
    string? LastError);

public sealed record MailingLiveViewModel(
    Guid Id,
    string Status,
    string StatusLabel,
    string StatusClass,
    string ScheduledAt,
    string StartedAt,
    string CompletedAt,
    string? ScheduledAtInput,
    string? LastError,
    MailingStatistics Statistics,
    IReadOnlyList<MailingRecipientLiveViewModel> Recipients);

public sealed record MailingRecipientLiveViewModel(
    Guid Id,
    string Email,
    string? Name,
    string Status,
    string StatusLabel,
    string StatusClass,
    int Attempts,
    string SentAt,
    string OpenedAt,
    int ClickCount,
    string? ClickedAt,
    string UnsubscribedAt,
    string? LastError);
