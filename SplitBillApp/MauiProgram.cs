using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using SplitBillApp.Services;
using SplitBillApp.ViewModels;
using SplitBillApp.Views;

namespace SplitBillApp;

public static class MauiProgram
{
public static MauiApp CreateMauiApp()
{
    var builder = MauiApp.CreateBuilder();
    builder
        .UseMauiApp<App>()
        .UseMauiCommunityToolkit()
        .ConfigureFonts(fonts =>
        {
            fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
        });

#if DEBUG
    builder.Logging.AddDebug();
#endif

    builder.AddSplitBillApiClient();

    // Auth, Session & Realtime Services
    builder.Services.AddHttpClient<IAuthApiClient, AuthApiClient>(client =>
    {
        client.BaseAddress = OperatingSystem.IsAndroid()
            ? new Uri("http://10.0.2.2:5088/")
            : new Uri("http://localhost:5088/");
        client.Timeout = TimeSpan.FromSeconds(30);
    });
    builder.Services.AddSingleton<IAuthSessionService, AuthSessionService>();
    builder.Services.AddSingleton<IGroupRealtimeService, NoOpGroupRealtimeService>();
    builder.Services.AddTransient<IErrorHandler, ModalErrorHandler>();

    builder.Services.AddTransient<AppShell>();

    // ViewModels
    builder.Services.AddTransient<RegisterViewModel>();
    builder.Services.AddTransient<LoginViewModel>();
    builder.Services.AddTransient<GroupsOverviewViewModel>();
    builder.Services.AddTransient<CreateGroupViewModel>();
    builder.Services.AddTransient<GroupDetailViewModel>();
    builder.Services.AddTransient<AddExpenseViewModel>();
    builder.Services.AddTransient<RecordSettlementViewModel>();

    // Views
    builder.Services.AddTransient<WelcomePage>();
    builder.Services.AddTransient<RegisterPage>();
    builder.Services.AddTransient<LoginPage>();
    builder.Services.AddTransient<GroupsOverviewPage>();
    builder.Services.AddTransient<CreateGroupPage>();
    builder.Services.AddTransient<GroupDetailPage>();
    builder.Services.AddTransient<AddExpensePage>();
    builder.Services.AddTransient<RecordSettlementPage>();

    return builder.Build();
}
}

