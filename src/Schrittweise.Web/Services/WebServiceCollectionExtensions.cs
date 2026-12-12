namespace Schrittweise.Web.Services;

public static class WebServiceCollectionExtensions
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddSingleton<AppState>();
        services.AddSingleton<SnackbarService>();
        services.AddSingleton<ReminderScheduler>();
        return services;
    }
}
