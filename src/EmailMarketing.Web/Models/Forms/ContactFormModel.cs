using System.ComponentModel.DataAnnotations;
using EmailMarketing.Core;

namespace EmailMarketing.Web.Models;

public sealed class ContactFormModel
{
    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    public string Email { get; set; } = string.Empty;

    public string? Name { get; set; }

    public ConsentStatus ConsentStatus { get; set; } = ConsentStatus.Unknown;

    public bool IsUnsubscribed { get; set; }

    public bool IsBlacklisted { get; set; }

    public List<AttributeFormRow> Attributes { get; set; } = [];
}
