using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class RecordSettlementPage : ContentPage
{
    public RecordSettlementPage(RecordSettlementViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
