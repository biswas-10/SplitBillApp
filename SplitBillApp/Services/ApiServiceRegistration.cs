using Microsoft.Extensions.DependencyInjection;

namespace SplitBillApp.Services;

public static class ApiServiceRegistration
{
    public static MauiAppBuilder AddSplitBillApiClient(this MauiAppBuilder builder)
    {
        // LEARN: On Android Emulator, 127.0.0.1 points to the emulated phone itself, NOT Windows.
        // 10.0.2.2 routes directly to the host Windows machine's port 5088.
        // (If testing on a physical Android phone via USB later, run `adb reverse tcp:5088 tcp:5088`
        // or use your PC's LAN IP.)
        var baseAddress = OperatingSystem.IsAndroid()
            ? new Uri("http://10.0.2.2:5088/")
            : new Uri("http://localhost:5088/");

        builder.Services.AddHttpClient<ISplitBillApiClient, SplitBillApiClient>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return builder;
    }
}
