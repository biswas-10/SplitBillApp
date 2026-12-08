using Microsoft.Extensions.DependencyInjection;

namespace SplitBillApp.Services;

public static class ApiServiceRegistration
{
    public static MauiAppBuilder AddSplitBillApiClient(this MauiAppBuilder builder)
    {
        var baseAddress = OperatingSystem.IsAndroid()
            ? new Uri("http://10.0.2.2:5088/")
            : new Uri("http://localhost:5088/");

        builder.Services.AddTransient<AuthenticatedHttpHandler>();

        builder.Services.AddHttpClient<ISplitBillApiClient, SplitBillApiClient>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddHttpMessageHandler<AuthenticatedHttpHandler>();

        return builder;
    }
}
