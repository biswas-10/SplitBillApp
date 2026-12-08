using Microsoft.Extensions.DependencyInjection;

namespace SplitBillApp.Views;

public partial class WelcomePage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;

    public WelcomePage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        var loginPage = _serviceProvider.GetRequiredService<LoginPage>();
        await Navigation.PushAsync(loginPage);
    }

    private async void OnRegisterClicked(object? sender, EventArgs e)
    {
        var registerPage = _serviceProvider.GetRequiredService<RegisterPage>();
        await Navigation.PushAsync(registerPage);
    }
}
