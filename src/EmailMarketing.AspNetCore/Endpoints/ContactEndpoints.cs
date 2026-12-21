using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EmailMarketing.AspNetCore;

internal static class ContactEndpoints
{
    public static void Map(RouteGroupBuilder api, string prefix)
    {
        api.MapGet("/contacts", async (ContactService service, CancellationToken ct) =>
        {
            var contacts = await service.ListAsync(ct);
            return Results.Ok(contacts.Select(ContactResponse.From));
        });

        api.MapGet("/contacts/{id:guid}", async (Guid id, ContactService service, CancellationToken ct) =>
            Results.Ok(ContactResponse.From(await service.GetAsync(id, ct))));

        api.MapPost("/contacts", async (
            CreateContactRequest request,
            ContactService service,
            CancellationToken ct) =>
        {
            var contact = await service.CreateAsync(
                request.Email,
                request.Name,
                request.Attributes,
                request.ConsentStatus,
                ct);
            return Results.Created($"{prefix}/contacts/{contact.Id}", ContactResponse.From(contact));
        });

        api.MapPut("/contacts/{id:guid}", async (
            Guid id,
            UpdateContactRequest request,
            ContactService service,
            CancellationToken ct) =>
        {
            var contact = await service.UpdateAsync(
                id,
                request.Email,
                request.Name,
                request.Attributes,
                request.IsUnsubscribed,
                request.IsBlacklisted,
                request.ConsentStatus,
                ct);
            return Results.Ok(ContactResponse.From(contact));
        });
    }
}
