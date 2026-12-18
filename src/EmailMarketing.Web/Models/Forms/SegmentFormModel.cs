using System.ComponentModel.DataAnnotations;
using EmailMarketing.Core;

namespace EmailMarketing.Web.Models;

public sealed class SegmentFormModel
{
    [Required(ErrorMessage = "Укажите название сегмента.")]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public SegmentKind Kind { get; set; } = SegmentKind.Static;

    public List<SegmentRuleFormRow> Rules { get; set; } = [];

    public List<Guid> SelectedContactIds { get; set; } = [];
}
