namespace EmailMarketing.Web.ViewModels;

public abstract class EditViewModelBase : ViewModelBase
{
    public Guid? Id { get; set; }

    public bool IsEdit => Id is not null;
}
