using System.ComponentModel.DataAnnotations;

namespace EmailMarketing.Web.Models;

public sealed class MailingFormModel
{
    [Required(ErrorMessage = "Укажите название рассылки.")]
    public string Name { get; set; } = string.Empty;

    public Guid? CampaignId { get; set; }

    public Guid? TemplateId { get; set; }

    public string? Subject { get; set; }

    public string? FromEmail { get; set; }

    public string? FromName { get; set; }

    public string? HtmlBody { get; set; }

    public string? TextBody { get; set; }

    public List<Guid> IncludeSegmentIds { get; set; } = [];

    public List<Guid> ExcludeSegmentIds { get; set; } = [];
}
