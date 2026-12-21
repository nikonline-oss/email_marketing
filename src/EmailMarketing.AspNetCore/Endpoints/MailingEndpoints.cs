using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EmailMarketing.AspNetCore;

internal static class MailingEndpoints
{
    public static void Map(RouteGroupBuilder api, string prefix)
    {
        api.MapGet("/mailings", async (
            Guid? campaignId,
            MailingService service,
            CancellationToken ct) =>
        {
            var mailings = await service.ListAsync(campaignId, ct);
            return Results.Ok(mailings.Select(MailingResponse.From));
        });

        api.MapGet("/mailings/{id:guid}", async (Guid id, MailingService service, CancellationToken ct) =>
            Results.Ok(MailingResponse.From(await service.GetAsync(id, ct))));

        api.MapPost("/mailings", async (
            CreateMailingRequest request,
            MailingService service,
            CancellationToken ct) =>
        {
            var mailing = await service.CreateAsync(ToCreateCommand(request), ct);
            return Results.Created(
                $"{prefix}/mailings/{mailing.Id}",
                MailingResponse.From(mailing));
        });

        api.MapPut("/mailings/{id:guid}", async (
            Guid id,
            UpdateMailingRequest request,
            MailingService service,
            CancellationToken ct) =>
        {
            var mailing = await service.UpdateDraftAsync(id, ToUpdateCommand(request), ct);
            return Results.Ok(MailingResponse.From(mailing));
        });

        api.MapPost("/mailings/{id:guid}/schedule", async (
            Guid id,
            ScheduleMailingRequest request,
            MailingService service,
            CancellationToken ct) =>
            Results.Ok(MailingResponse.From(await service.ScheduleAsync(id, request.ScheduledAt, ct))));

        api.MapPost("/mailings/{id:guid}/send-now", async (
            Guid id,
            MailingService service,
            CancellationToken ct) =>
            Results.Ok(MailingResponse.From(await service.SendNowAsync(id, ct))));

        api.MapPost("/mailings/{id:guid}/test", async (
            Guid id,
            TestMailingRequest request,
            MailingService service,
            CancellationToken ct) =>
        {
            await service.SendTestAsync(
                id,
                new TestSendCommand(request.ToEmail, request.Name, request.Attributes),
                ct);
            return Results.Ok(new OperationMessageResponse("Test email sent."));
        });

        api.MapPost("/mailings/{id:guid}/pause", async (
            Guid id,
            MailingService service,
            CancellationToken ct) =>
            Results.Ok(MailingResponse.From(await service.PauseAsync(id, ct))));

        api.MapPost("/mailings/{id:guid}/resume", async (
            Guid id,
            MailingService service,
            CancellationToken ct) =>
            Results.Ok(MailingResponse.From(await service.ResumeAsync(id, ct))));

        api.MapPost("/mailings/{id:guid}/cancel", async (
            Guid id,
            MailingService service,
            CancellationToken ct) =>
            Results.Ok(MailingResponse.From(await service.CancelAsync(id, ct))));

        api.MapGet("/mailings/{id:guid}/statistics", async (
            Guid id,
            MailingService service,
            CancellationToken ct) =>
            Results.Ok(await service.GetStatisticsAsync(id, ct)));

        api.MapGet("/mailings/{id:guid}/recipients", async (
            Guid id,
            MailingService service,
            CancellationToken ct) =>
        {
            var recipients = await service.GetRecipientsAsync(id, ct);
            return Results.Ok(recipients.Select(RecipientResponse.From));
        });
    }

    private static CreateMailingCommand ToCreateCommand(CreateMailingRequest request) => new(
        request.CampaignId,
        request.TemplateId,
        request.Name,
        request.Subject,
        request.HtmlBody,
        request.TextBody,
        request.FromEmail,
        request.FromName,
        request.Segments?
            .Select(item => new MailingSegmentCommand(item.SegmentId, item.Include))
            .ToList() ?? []);

    private static UpdateMailingCommand ToUpdateCommand(UpdateMailingRequest request) => new(
        request.CampaignId,
        request.Name,
        request.Subject,
        request.HtmlBody,
        request.TextBody,
        request.FromEmail,
        request.FromName,
        request.Segments?
            .Select(item => new MailingSegmentCommand(item.SegmentId, item.Include))
            .ToList() ?? []);
}
