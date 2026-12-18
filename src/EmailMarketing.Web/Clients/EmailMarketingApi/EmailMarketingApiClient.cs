using EmailMarketing.AspNetCore;
using EmailMarketing.Core;

namespace EmailMarketing.Web.Clients;

public sealed class EmailMarketingApiClient : EmailMarketingApiClientBase
{
    public EmailMarketingApiClient(HttpClient http)
        : base(http)
    {
    }

    // Campaigns

    public Task<List<CampaignResponse>> GetCampaignsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<CampaignResponse>>("api/email-marketing/campaigns", cancellationToken);

    public Task<CampaignResponse> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<CampaignResponse>($"api/email-marketing/campaigns/{id}", cancellationToken);

    public Task<CampaignResponse> CreateCampaignAsync(
        CreateCampaignRequest request,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<CreateCampaignRequest, CampaignResponse>(
            "api/email-marketing/campaigns",
            request,
            cancellationToken);

    public Task<CampaignResponse> UpdateCampaignAsync(
        Guid id,
        UpdateCampaignRequest request,
        CancellationToken cancellationToken = default) =>
        PutJsonAsync<UpdateCampaignRequest, CampaignResponse>(
            $"api/email-marketing/campaigns/{id}",
            request,
            cancellationToken);

    // Contacts

    public Task<List<ContactResponse>> GetContactsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<ContactResponse>>("api/email-marketing/contacts", cancellationToken);

    public Task<ContactResponse> GetContactAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<ContactResponse>($"api/email-marketing/contacts/{id}", cancellationToken);

    public Task<ContactResponse> CreateContactAsync(
        CreateContactRequest request,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<CreateContactRequest, ContactResponse>(
            "api/email-marketing/contacts",
            request,
            cancellationToken);

    public Task<ContactResponse> UpdateContactAsync(
        Guid id,
        UpdateContactRequest request,
        CancellationToken cancellationToken = default) =>
        PutJsonAsync<UpdateContactRequest, ContactResponse>(
            $"api/email-marketing/contacts/{id}",
            request,
            cancellationToken);

    // Segments

    public Task<List<SegmentResponse>> GetSegmentsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<SegmentResponse>>("api/email-marketing/segments", cancellationToken);

    public Task<SegmentResponse> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<SegmentResponse>($"api/email-marketing/segments/{id}", cancellationToken);

    public Task<SegmentResponse> CreateSegmentAsync(
        CreateSegmentRequest request,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<CreateSegmentRequest, SegmentResponse>(
            "api/email-marketing/segments",
            request,
            cancellationToken);

    public Task<SegmentResponse> UpdateSegmentAsync(
        Guid id,
        UpdateSegmentRequest request,
        CancellationToken cancellationToken = default) =>
        PutJsonAsync<UpdateSegmentRequest, SegmentResponse>(
            $"api/email-marketing/segments/{id}",
            request,
            cancellationToken);

    public Task<List<ContactResponse>> GetSegmentMembersAsync(
        Guid segmentId,
        CancellationToken cancellationToken = default) =>
        GetAsync<List<ContactResponse>>(
            $"api/email-marketing/segments/{segmentId}/members",
            cancellationToken);

    public async Task AddContactToSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        using var response = await Http.PostAsync(
            $"api/email-marketing/segments/{segmentId}/contacts/{contactId}",
            null,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task RemoveContactFromSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        using var response = await Http.DeleteAsync(
            $"api/email-marketing/segments/{segmentId}/contacts/{contactId}",
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    // Templates

    public Task<List<TemplateResponse>> GetTemplatesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<TemplateResponse>>("api/email-marketing/templates", cancellationToken);

    public Task<TemplateResponse> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<TemplateResponse>($"api/email-marketing/templates/{id}", cancellationToken);

    public Task<TemplateResponse> CreateTemplateAsync(
        CreateTemplateRequest request,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<CreateTemplateRequest, TemplateResponse>(
            "api/email-marketing/templates",
            request,
            cancellationToken);

    public Task<TemplateResponse> UpdateTemplateAsync(
        Guid id,
        UpdateTemplateRequest request,
        CancellationToken cancellationToken = default) =>
        PutJsonAsync<UpdateTemplateRequest, TemplateResponse>(
            $"api/email-marketing/templates/{id}",
            request,
            cancellationToken);

    // Settings

    public Task<EmailMarketingSettingsResponse> GetSettingsAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<EmailMarketingSettingsResponse>("api/email-marketing/settings", cancellationToken);

    public Task<EmailMarketingSettingsResponse> UpdateSettingsAsync(
        UpdateEmailMarketingSettingsRequest request,
        CancellationToken cancellationToken = default) =>
        PutJsonAsync<UpdateEmailMarketingSettingsRequest, EmailMarketingSettingsResponse>(
            "api/email-marketing/settings",
            request,
            cancellationToken);

    // Mailings

    public Task<List<MailingResponse>> GetMailingsAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default)
    {
        var path = campaignId is null
            ? "api/email-marketing/mailings"
            : $"api/email-marketing/mailings?campaignId={campaignId.Value}";
        return GetAsync<List<MailingResponse>>(path, cancellationToken);
    }

    public Task<MailingResponse> GetMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<MailingResponse>($"api/email-marketing/mailings/{id}", cancellationToken);

    public Task<MailingResponse> CreateMailingAsync(
        CreateMailingRequest request,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<CreateMailingRequest, MailingResponse>(
            "api/email-marketing/mailings",
            request,
            cancellationToken);

    public Task<MailingResponse> UpdateMailingAsync(
        Guid id,
        UpdateMailingRequest request,
        CancellationToken cancellationToken = default) =>
        PutJsonAsync<UpdateMailingRequest, MailingResponse>(
            $"api/email-marketing/mailings/{id}",
            request,
            cancellationToken);

    public Task<MailingResponse> ScheduleMailingAsync(
        Guid id,
        ScheduleMailingRequest request,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<ScheduleMailingRequest, MailingResponse>(
            $"api/email-marketing/mailings/{id}/schedule",
            request,
            cancellationToken);

    public Task<MailingResponse> SendMailingNowAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        PostJsonAsync<object, MailingResponse>(
            $"api/email-marketing/mailings/{id}/send-now",
            new { },
            cancellationToken);

    public Task<MailingResponse> PauseMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostJsonAsync<object, MailingResponse>(
            $"api/email-marketing/mailings/{id}/pause",
            new { },
            cancellationToken);

    public Task<MailingResponse> ResumeMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostJsonAsync<object, MailingResponse>(
            $"api/email-marketing/mailings/{id}/resume",
            new { },
            cancellationToken);

    public Task<MailingResponse> CancelMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostJsonAsync<object, MailingResponse>(
            $"api/email-marketing/mailings/{id}/cancel",
            new { },
            cancellationToken);

    public async Task SendTestAsync(
        Guid id,
        TestMailingRequest request,
        CancellationToken cancellationToken = default)
    {
        await PostJsonAsync<TestMailingRequest, OperationMessageResponse>(
            $"api/email-marketing/mailings/{id}/test",
            request,
            cancellationToken);
    }

    public Task<MailingStatistics> GetMailingStatisticsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        GetAsync<MailingStatistics>($"api/email-marketing/mailings/{id}/statistics", cancellationToken);

    public Task<List<RecipientResponse>> GetMailingRecipientsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        GetAsync<List<RecipientResponse>>($"api/email-marketing/mailings/{id}/recipients", cancellationToken);
}
