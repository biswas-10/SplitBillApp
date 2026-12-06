using CommunityToolkit.Maui;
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

        // Swap InMemoryMockSplitLedgerService for HttpClient implementation when connecting ASP.NET Core Web API
        builder.Services.AddSingleton<ISplitLedgerApiService, InMemoryMockSplitLedgerService>();

        // ViewModels
        builder.Services.AddTransient<GroupsOverviewViewModel>();
        builder.Services.AddTransient<GroupDetailViewModel>();
        builder.Services.AddTransient<AddExpenseViewModel>();
        builder.Services.AddTransient<RecordSettlementViewModel>();
        builder.Services.AddTransient<CreateGroupViewModel>();

        // Pages
        builder.Services.AddTransient<GroupsOverviewPage>();
        builder.Services.AddTransient<GroupDetailPage>();
        builder.Services.AddTransient<AddExpensePage>();
        builder.Services.AddTransient<RecordSettlementPage>();
        builder.Services.AddTransient<CreateGroupPage>();

        return builder.Build();
    }
}