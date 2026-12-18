using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EmailMarketing.AspNetCore;

internal static class TemplateEndpoints
{
    public static void Map(RouteGroupBuilder api, string prefix)
    {
        api.MapGet("/templates", async (TemplateService service, CancellationToken ct) =>
        {
            var templates = await service.ListAsync(ct);
            return Results.Ok(templates.Select(TemplateResponse.From));
        });

        api.MapGet("/templates/{id:guid}", async (Guid id, TemplateService service, CancellationToken ct) =>
            Results.Ok(TemplateResponse.From(await service.GetAsync(id, ct))));

        api.MapPost("/templates", async (
            CreateTemplateRequest request,
            TemplateService service,
            CancellationToken ct) =>
        {
            var template = await service.CreateAsync(
                request.Name,
                request.Subject,
                request.HtmlBody,
                request.TextBody,
                request.Description,
                ct);
            return Results.Created(
                $"{prefix}/templates/{template.Id}",
                TemplateResponse.From(template));
        });

        api.MapPut("/templates/{id:guid}", async (
            Guid id,
            UpdateTemplateRequest request,
            TemplateService service,
            CancellationToken ct) =>
        {
            var template = await service.UpdateAsync(
                id,
                request.Name,
                request.Subject,
                request.HtmlBody,
                request.TextBody,
                request.Description,
                ct);
            return Results.Ok(TemplateResponse.From(template));
        });
    }
}
