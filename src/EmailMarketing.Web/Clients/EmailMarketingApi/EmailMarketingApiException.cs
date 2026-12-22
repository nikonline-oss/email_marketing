namespace EmailMarketing.Web.Clients;

public sealed class EmailMarketingApiException : Exception
{
    public EmailMarketingApiException(int statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
