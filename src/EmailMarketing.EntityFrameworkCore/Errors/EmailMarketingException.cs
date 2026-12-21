namespace EmailMarketing.EntityFrameworkCore;

public sealed class EmailMarketingException : Exception
{
    public EmailMarketingException(EmailMarketingErrorKind kind, string message, string? errorCode = null)
        : base(message)
    {
        Kind = kind;
        ErrorCode = errorCode ?? kind.ToString();
    }

    public EmailMarketingErrorKind Kind { get; }

    public string ErrorCode { get; }

    public static EmailMarketingException Validation(string message, string? errorCode = null) =>
        new(EmailMarketingErrorKind.InvalidRequest, message, errorCode);

    public static EmailMarketingException NotFound(string message, string? errorCode = null) =>
        new(EmailMarketingErrorKind.NotFound, message, errorCode);

    public static EmailMarketingException Conflict(string message, string? errorCode = null) =>
        new(EmailMarketingErrorKind.Conflict, message, errorCode);
}
