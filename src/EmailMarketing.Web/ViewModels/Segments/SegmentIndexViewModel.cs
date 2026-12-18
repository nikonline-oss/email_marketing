using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.ViewModels;

public sealed class SegmentIndexViewModel : ViewModelBase
{
    public List<SegmentResponse> Segments { get; set; } = [];
}
