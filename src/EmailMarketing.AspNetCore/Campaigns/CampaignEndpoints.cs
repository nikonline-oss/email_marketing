using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EmailMarketing.AspNetCore;

internal static class CampaignEndpoints
{
    public static void Map(RouteGroupBuilder api, string prefix)
    {
        api.MapGet("/campaigns", async (CampaignService service, CancellationToken ct) =>
        {
            var campaigns = await service.ListAsync(ct);
            return Results.Ok(campaigns.Select(CampaignResponse.From));
        });

        api.MapGet("/campaigns/{id:guid}", async (Guid id, CampaignService service, CancellationToken ct) =>
            Results.Ok(CampaignResponse.From(await service.GetAsync(id, ct))));

        api.MapPost("/campaigns", async (
            CreateCampaignRequest request,
            CampaignService service,
            CancellationToken ct) =>
        {
            var campaign = await service.CreateAsync(request.Name, request.Description, ct);
            return Results.Created(
                $"{prefix}/campaigns/{campaign.Id}",
                CampaignResponse.From(campaign));
        });

        api.MapPut("/campaigns/{id:guid}", async (
            Guid id,
            UpdateCampaignRequest request,
            CampaignService service,
            CancellationToken ct) =>
        {
            var campaign = await service.UpdateAsync(
                id,
                request.Name,
                request.Description,
                request.IsActive,
                ct);
            return Results.Ok(CampaignResponse.From(campaign));
        });
    }
}
