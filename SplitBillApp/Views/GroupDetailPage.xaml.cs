using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class GroupDetailPage : ContentPage
{
    private readonly GroupDetailViewModel _viewModel;

    public GroupDetailPage(GroupDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.GroupId != Guid.Empty)
        {
            await _viewModel.LoadGroupAsync();
        }
    }
}
