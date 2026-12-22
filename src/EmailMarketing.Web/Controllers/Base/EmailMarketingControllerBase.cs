using EmailMarketing.Core;

namespace EmailMarketing.Web.Controllers;

public abstract class EmailMarketingControllerBase : AuthorizedControllerBase
{
    protected EmailMarketingControllerBase(EmailMarketingClient client)
    {
        Client = client;
    }

    protected EmailMarketingClient Client { get; }

    protected static string DescribeError(Exception exception) => exception.Message;
}
