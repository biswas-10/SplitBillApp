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
            .UseMauiCommunityToolkit().ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Phase 3A: HttpClient + ISplitBillApiClient -> SplitBillApiClient (10.0.2.2:5088 on Android)
        builder.AddSplitBillApiClient();

        // Phase 3B: ViewModels
        builder.Services.AddTransient<GroupsOverviewViewModel>();
        builder.Services.AddTransient<CreateGroupViewModel>();
        builder.Services.AddTransient<GroupDetailViewModel>();
        builder.Services.AddTransient<AddExpenseViewModel>();
        builder.Services.AddTransient<RecordSettlementViewModel>();

        // Phase 3C: Views
        builder.Services.AddTransient<GroupsOverviewPage>();
        builder.Services.AddTransient<CreateGroupPage>();
        builder.Services.AddTransient<GroupDetailPage>();
        builder.Services.AddTransient<AddExpensePage>();
        builder.Services.AddTransient<RecordSettlementPage>();

        return builder.Build();
    }
}



