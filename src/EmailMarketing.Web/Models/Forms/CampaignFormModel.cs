using System.ComponentModel.DataAnnotations;

namespace EmailMarketing.Web.Models;

public sealed class CampaignFormModel
{
    [Required(ErrorMessage = "Укажите название кампании.")]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}
