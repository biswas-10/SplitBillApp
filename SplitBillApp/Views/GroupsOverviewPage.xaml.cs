using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class GroupsOverviewPage : ContentPage
{
    private readonly GroupsOverviewViewModel _viewModel;

    public GroupsOverviewPage(GroupsOverviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadGroupsAsync();
    }
}
