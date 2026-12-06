using SplitBillApp.Models;
using SplitBillApp.PageModels;

namespace SplitBillApp.Pages
{
    public partial class MainPage : ContentPage
    {
        public MainPage(MainPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}