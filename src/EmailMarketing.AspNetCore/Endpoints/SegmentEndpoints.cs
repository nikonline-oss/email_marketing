using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EmailMarketing.AspNetCore;

internal static class SegmentEndpoints
{
    public static void Map(RouteGroupBuilder api, string prefix)
    {
        api.MapGet("/segments", async (SegmentService service, CancellationToken ct) =>
        {
            var segments = await service.ListAsync(ct);
            return Results.Ok(segments.Select(SegmentResponse.From));
        });

        api.MapGet("/segments/{id:guid}", async (Guid id, SegmentService service, CancellationToken ct) =>
            Results.Ok(SegmentResponse.From(await service.GetAsync(id, ct))));

        api.MapPost("/segments", async (
            CreateSegmentRequest request,
            SegmentService service,
            CancellationToken ct) =>
        {
            var segment = await service.CreateAsync(
                request.Name,
                request.Description,
                request.Kind,
                request.Rules,
                ct);
            return Results.Created($"{prefix}/segments/{segment.Id}", SegmentResponse.From(segment));
        });

        api.MapPut("/segments/{id:guid}", async (
            Guid id,
            UpdateSegmentRequest request,
            SegmentService service,
            CancellationToken ct) =>
        {
            var segment = await service.UpdateAsync(
                id,
                request.Name,
                request.Description,
                request.Rules,
                ct);
            return Results.Ok(SegmentResponse.From(segment));
        });

        api.MapPost("/segments/{id:guid}/contacts/{contactId:guid}", async (
            Guid id,
            Guid contactId,
            SegmentService service,
            CancellationToken ct) =>
        {
            await service.AddContactAsync(id, contactId, ct);
            return Results.NoContent();
        });

        api.MapDelete("/segments/{id:guid}/contacts/{contactId:guid}", async (
            Guid id,
            Guid contactId,
            SegmentService service,
            CancellationToken ct) =>
        {
            await service.RemoveContactAsync(id, contactId, ct);
            return Results.NoContent();
        });

        api.MapGet("/segments/{id:guid}/members", async (
            Guid id,
            SegmentService service,
            CancellationToken ct) =>
        {
            var contacts = await service.GetMembersAsync(id, ct);
            return Results.Ok(contacts.Select(ContactResponse.From));
        });
    }
}
