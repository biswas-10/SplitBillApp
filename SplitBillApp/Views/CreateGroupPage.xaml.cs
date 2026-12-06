using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class CreateGroupPage : ContentPage
{
    public CreateGroupPage(CreateGroupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
