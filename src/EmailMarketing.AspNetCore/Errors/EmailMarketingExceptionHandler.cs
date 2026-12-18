using EmailMarketing.Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace EmailMarketing.AspNetCore;

public sealed class EmailMarketingExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is EmailMarketingException marketingException)
        {
            var statusCode = marketingException.Kind switch
            {
                EmailMarketingErrorKind.InvalidRequest => StatusCodes.Status400BadRequest,
                EmailMarketingErrorKind.NotFound => StatusCodes.Status404NotFound,
                EmailMarketingErrorKind.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };

            await Results.Problem(
                    statusCode: statusCode,
                    title: "Email marketing request failed",
                    detail: marketingException.Message,
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = marketingException.ErrorCode
                    })
                .ExecuteAsync(httpContext);
            return true;
        }

        if (exception is EmailDeliveryException deliveryException)
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status502BadGateway,
                    title: "Email delivery failed",
                    detail: deliveryException.Message,
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = "email_delivery_failed"
                    })
                .ExecuteAsync(httpContext);
            return true;
        }

        return false;
    }
}
