using Microsoft.Extensions.DependencyInjection;

namespace SplitBillApp.Services;

public static class ApiServiceRegistration
{
    public static MauiAppBuilder AddSplitBillApiClient(this MauiAppBuilder builder)
    {
        var baseAddress = SplitBillApp.Services.ApiEndpoints.BaseUri;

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

