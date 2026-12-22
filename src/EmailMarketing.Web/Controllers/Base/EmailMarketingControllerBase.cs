namespace EmailMarketing.Web.Controllers;

public abstract class EmailMarketingControllerBase : AuthorizedControllerBase
{
    protected EmailMarketingControllerBase(EmailMarketingApiClient client)
    {
        Client = client;
    }

    protected EmailMarketingApiClient Client { get; }

    protected static string DescribeError(Exception exception) => exception switch
    {
        EmailMarketingApiException apiException => apiException.Message,
        HttpRequestException => "Не удалось связаться с EmailMarketing API. Убедитесь, что API запущен.",
        TaskCanceledException => "Превышено время ожидания ответа API.",
        _ => exception.Message
    };
}
