using Microsoft.Extensions.DependencyInjection;
using Schrittweise.Application.Common;
using Schrittweise.Infrastructure.Browser;
using Schrittweise.Infrastructure.Persistence;

namespace Schrittweise.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Everything is stored in the browser: no server, no account.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<BrowserInterop>();
        services.AddSingleton<BrowserStorage>();
        services.AddSingleton<IBrowserNotifications, BrowserNotifications>();
        services.AddSingleton<IRoutineRepository, RoutineRepository>();
        services.AddSingleton<ITodoRepository, TodoRepository>();
        services.AddSingleton<IFocusSessionRepository, FocusSessionRepository>();
        services.AddSingleton<ISettingsRepository, SettingsRepository>();
        return services;
    }
}
