using SplitBillApp.Pages;
using SplitBillApp.Services;

namespace SplitBillApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var auth = new MinimalCollabAuthService();
        var activeUser = Task.Run(() => auth.GetActiveUsernameAsync()).GetAwaiter().GetResult();

        Page startPage = !string.IsNullOrWhiteSpace(activeUser)
            ? new AppShell()
            : new NavigationPage(new MinimalCollabPage());

        return new Window(startPage);
    }
}
