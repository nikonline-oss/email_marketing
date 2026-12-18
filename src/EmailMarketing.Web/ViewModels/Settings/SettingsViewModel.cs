using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    public SettingsFormModel Form { get; set; } = new();
}
