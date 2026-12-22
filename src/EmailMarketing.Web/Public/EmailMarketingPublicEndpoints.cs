using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EmailMarketing.Web;

public static class EmailMarketingPublicEndpoints
{
    private static readonly byte[] OpenPixel = Convert.FromBase64String(
        "R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw==");

    public static IEndpointRouteBuilder MapEmailMarketingPublicEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider
            .GetRequiredService<IOptions<EmailMarketingOptions>>()
            .Value;

        var unsubscribePath = NormalizePath(
            options.UnsubscribePath,
            "/email-marketing/unsubscribe");
        var openPath = NormalizePath(
            options.OpenTrackingPath,
            "/email-marketing/open");
        var clickPath = NormalizePath(
            options.ClickTrackingPath,
            "/email-marketing/click");

        endpoints.MapGet(unsubscribePath, async (
            string? token,
            EmailTrackingService service,
            CancellationToken ct) =>
        {
            var unsubscribed = await service.UnsubscribeAsync(token, ct);
            if (!unsubscribed)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Invalid unsubscribe link",
                    detail: "The unsubscribe link is invalid or has expired.");
            }

            return Results.Content(
                """
                <!doctype html>
                <html lang="ru">
                <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Вы отписаны</title></head>
                <body style="font-family:system-ui,-apple-system,Segoe UI,sans-serif;background:#f8fafc;color:#0f172a">
                  <main style="max-width:560px;margin:80px auto;padding:32px;background:#fff;border:1px solid #e2e8f0;border-radius:16px">
                    <h1 style="margin-top:0">Вы отписаны от рассылки</h1>
                    <p>Мы больше не будем отправлять на этот адрес маркетинговые письма.</p>
                  </main>
                </body>
                </html>
                """,
                "text/html; charset=utf-8");
        });

        endpoints.MapGet(openPath, async (
            string? token,
            EmailTrackingService service,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            try
            {
                await service.MarkOpenedAsync(token, ct);
            }
            catch
            {
                // An open tracking pixel must never break the email rendering.
            }

            httpContext.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate, max-age=0";
            httpContext.Response.Headers.Pragma = "no-cache";
            httpContext.Response.Headers.Expires = "0";
            return Results.Bytes(OpenPixel, "image/gif");
        });

        endpoints.MapGet(clickPath, async (
            string? token,
            string? url,
            string? sig,
            EmailTrackingService service,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!ClickTrackingUrlBuilder.Validate(options, token, url, sig))
            {
                return Results.NotFound();
            }

            if (!await service.MarkClickedAsync(token, ct))
            {
                return Results.NotFound();
            }

            httpContext.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate, max-age=0";
            httpContext.Response.Headers.Pragma = "no-cache";
            return Results.Redirect(url!, permanent: false);
        });

        return endpoints;
    }

    private static string NormalizePath(string? path, string fallback) =>
        string.IsNullOrWhiteSpace(path) ? fallback : "/" + path.Trim().Trim('/');
}
