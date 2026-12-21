namespace EmailMarketing.EntityFrameworkCore;

public sealed record MailingStatistics(
    int Total,
    int Pending,
    int Sent,
    int Failed,
    int Skipped,
    int Opened,
    int Unsubscribed,
    int Clicked = 0,
    int ClickCount = 0);
