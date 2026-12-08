using Microsoft.Extensions.DependencyInjection;
using SplitBill.Application.Services;

namespace SplitBill.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuthService>();
        services.AddScoped<GroupService>();
        services.AddScoped<LedgerService>();
        return services;
    }
}
