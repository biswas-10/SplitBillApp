using Microsoft.Extensions.DependencyInjection;
using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class RegisterPage : ContentPage
{
    public RegisterPage(RegisterViewModel viewModel, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        BindingContext = viewModel;

        viewModel.OnRegisteredNavigateToLoginAsync = async registeredUsername =>
        {
            var loginPage = serviceProvider.GetRequiredService<LoginPage>();
            loginPage.PrepareFromRegistration(
                registeredUsername,
                $"Account @{registeredUsername} created! Review your saved credentials and sign in.");

            await Navigation.PushAsync(loginPage);
            Navigation.RemovePage(this);
        };
    }
    private void OnToggleThemeClicked(object sender, EventArgs e)
        => App.ToggleTheme();
}