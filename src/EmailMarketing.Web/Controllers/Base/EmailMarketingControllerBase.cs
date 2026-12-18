using EmailMarketing.Web.Clients;

namespace EmailMarketing.Web.Controllers;

public abstract class EmailMarketingControllerBase : AuthorizedControllerBase
{
    protected EmailMarketingControllerBase(EmailMarketingApiClient api)
    {
        Api = api;
    }

    protected EmailMarketingApiClient Api { get; }

    protected static string DescribeApiError(Exception exception) => exception switch
    {
        EmailMarketingApiException apiException => apiException.Message,
        HttpRequestException => "Не удалось связаться с EmailMarketing API. Убедитесь, что API запущен.",
        TaskCanceledException => "Превышено время ожидания ответа API.",
        _ => exception.Message
    };
}
