using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class RecordSettlementPage : ContentPage
{
    private readonly RecordSettlementViewModel _viewModel;

    public RecordSettlementPage(RecordSettlementViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadGroupDataAsync();
    }
}