using SplitBillApp.Views;

namespace SplitBillApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(nameof(GroupDetailPage), typeof(GroupDetailPage));
        Routing.RegisterRoute(nameof(AddExpensePage), typeof(AddExpensePage));
        Routing.RegisterRoute(nameof(RecordSettlementPage), typeof(RecordSettlementPage));
        Routing.RegisterRoute(nameof(CreateGroupPage), typeof(CreateGroupPage));
    }

    public static async Task DisplayToastAsync(string message)
    {
        if (Shell.Current is Shell shell)
        {
            await shell.DisplayAlertAsync("SplitLedger", message, "OK");
        }
    }
}
