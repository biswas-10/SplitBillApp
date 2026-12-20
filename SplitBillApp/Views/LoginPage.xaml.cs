using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _viewModel;
    private string? _preselectedUsername;
    private string? _confirmationBanner;

    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void PrepareFromRegistration(string username, string banner)
    {
        _preselectedUsername = username;
        _confirmationBanner = banner;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync(_preselectedUsername, _confirmationBanner);
    }
    private void OnToggleThemeClicked(object sender, EventArgs e)
        => App.ToggleTheme();
}