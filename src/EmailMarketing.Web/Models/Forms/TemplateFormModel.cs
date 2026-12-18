using System.ComponentModel.DataAnnotations;

namespace EmailMarketing.Web.Models;

public sealed class TemplateFormModel
{
    [Required(ErrorMessage = "Укажите название шаблона.")]
    public string Name { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите HTML-содержимое.")]
    public string HtmlBody { get; set; } = string.Empty;

    public string? TextBody { get; set; }

    public string? Description { get; set; }
}
