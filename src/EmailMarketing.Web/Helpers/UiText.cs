using System.Globalization;
using EmailMarketing.Core;

namespace EmailMarketing.Web.Helpers;

public static class UiText
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public static string MailingStatusLabel(MailingStatus status) => status switch
    {
        MailingStatus.Draft => "Черновик",
        MailingStatus.Scheduled => "Запланирована",
        MailingStatus.Preparing => "Подготовка",
        MailingStatus.Sending => "Отправляется",
        MailingStatus.Paused => "Пауза",
        MailingStatus.Sent => "Отправлена",
        MailingStatus.Cancelled => "Отменена",
        MailingStatus.Failed => "Ошибка",
        _ => status.ToString()
    };

    public static string MailingStatusClass(MailingStatus status) => status switch
    {
        MailingStatus.Draft => "status-draft",
        MailingStatus.Scheduled => "status-scheduled",
        MailingStatus.Preparing => "status-preparing",
        MailingStatus.Sending => "status-sending",
        MailingStatus.Paused => "status-paused",
        MailingStatus.Sent => "status-sent",
        MailingStatus.Cancelled => "status-cancelled",
        MailingStatus.Failed => "status-failed",
        _ => "status-draft"
    };

    public static string RecipientStatusLabel(RecipientStatus status) => status switch
    {
        RecipientStatus.Pending => "Ожидает",
        RecipientStatus.Sent => "Отправлено",
        RecipientStatus.Failed => "Ошибка",
        RecipientStatus.Skipped => "Пропущено",
        _ => status.ToString()
    };

    public static string RecipientStatusClass(RecipientStatus status) => status switch
    {
        RecipientStatus.Pending => "status-pending",
        RecipientStatus.Sent => "status-sent",
        RecipientStatus.Failed => "status-failed",
        RecipientStatus.Skipped => "status-cancelled",
        _ => "status-draft"
    };

    public static string ConsentStatusLabel(ConsentStatus status) => status switch
    {
        EmailMarketing.EntityFrameworkCore.ConsentStatus.Unknown => "Неизвестно",
        EmailMarketing.EntityFrameworkCore.ConsentStatus.Confirmed => "Подтверждено",
        EmailMarketing.EntityFrameworkCore.ConsentStatus.Declined => "Отклонено",
        _ => status.ToString()
    };

    public static string ConsentStatusClass(ConsentStatus status) => status switch
    {
        EmailMarketing.EntityFrameworkCore.ConsentStatus.Confirmed => "status-sent",
        EmailMarketing.EntityFrameworkCore.ConsentStatus.Declined => "status-failed",
        _ => "status-draft"
    };

    public static string SegmentKindLabel(SegmentKind kind) => kind switch
    {
        SegmentKind.Static => "Статический",
        SegmentKind.Dynamic => "Динамический",
        _ => kind.ToString()
    };

    public static string SegmentKindClass(SegmentKind kind) =>
        kind == SegmentKind.Dynamic ? "status-scheduled" : "status-draft";

    public static string RuleOperator(SegmentRuleOperator value) => value switch
    {
        SegmentRuleOperator.Equals => "равно",
        SegmentRuleOperator.NotEquals => "не равно",
        SegmentRuleOperator.Contains => "содержит",
        SegmentRuleOperator.StartsWith => "начинается с",
        SegmentRuleOperator.EndsWith => "заканчивается на",
        SegmentRuleOperator.Exists => "существует",
        SegmentRuleOperator.NotExists => "не существует",
        _ => value.ToString()
    };

    public static string FormatDate(DateTimeOffset? value) =>
        value is null ? "—" : value.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Russian);

    public static string FormatNumber(int value) => value.ToString("N0", Russian);

    public static int Percent(int value, int total) =>
        total <= 0 ? 0 : (int)Math.Round(100.0 * value / total, MidpointRounding.AwayFromZero);
}
