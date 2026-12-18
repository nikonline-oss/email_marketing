using EmailMarketing.AspNetCore;
using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class SegmentEditViewModel : EditViewModelBase
{
    public SegmentFormModel Form { get; set; } = new();
    public List<ContactResponse> Contacts { get; set; } = [];
}
