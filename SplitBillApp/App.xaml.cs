using Microsoft.Extensions.DependencyInjection;
using SplitBillApp.Services;
using SplitBillApp.Views;

namespace SplitBillApp;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAuthSessionService _authSession;

    public App(IServiceProvider serviceProvider, IAuthSessionService authSession)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        _authSession = authSession;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var splash = new ContentPage
        {
            BackgroundColor = Color.FromArgb("#F6FBF5"),
            Content = new VerticalStackLayout
            {
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Spacing = 14,
                Children =
                {
                    new Border
                    {
                        BackgroundColor = Color.FromArgb("#000000"),
                        Stroke = Color.FromArgb("#469430"),
                        StrokeThickness = 2,
                        WidthRequest = 96,
                        HeightRequest = 96,
                        Padding = 16,
                        Content = new Image { Source = "applogo.png", Aspect = Aspect.AspectFit }
                    },
                    new ActivityIndicator { IsRunning = true, Color = Color.FromArgb("#60BB46") }
                }
            }
        };

        var window = new Window(splash);
        _ = RouteInitialWindowAsync(window);
        return window;
    }

    private async Task RouteInitialWindowAsync(Window window)
    {
        bool hasSession = false;
        try
        {
            hasSession = await _authSession.TryRestoreActiveSessionAsync();
        }
        catch
        {
            hasSession = false;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            window.Page = hasSession
                ? _serviceProvider.GetRequiredService<AppShell>()
                : CreateWelcomeNavigationPage();
        });
    }

    public void SwitchToMainAppShell()
    {
        if (Windows.Count > 0)
        {
            Windows[0].Page = _serviceProvider.GetRequiredService<AppShell>();
        }
    }

    public void SwitchToWelcomePage()
    {
        if (Windows.Count > 0)
        {
            Windows[0].Page = CreateWelcomeNavigationPage();
        }
    }

    private NavigationPage CreateWelcomeNavigationPage()
    {
        var welcome = _serviceProvider.GetRequiredService<WelcomePage>();
        return new NavigationPage(welcome)
        {
            BarBackgroundColor = Color.FromArgb("#60BB46"),
            BarTextColor = Colors.White
        };
    }
    public static void ToggleTheme()
    {
        if (Current is null) return;
        Current.UserAppTheme = Current.UserAppTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
    }
}