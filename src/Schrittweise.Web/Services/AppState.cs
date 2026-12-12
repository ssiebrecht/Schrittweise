using MediatR;
using Schrittweise.Application.Settings;
using Schrittweise.Application.Startup;
using Schrittweise.Infrastructure.Persistence;

namespace Schrittweise.Web.Services;

/// <summary>App-wide state: the settings every screen depends on (font size, onboarding).</summary>
public sealed class AppState(IMediator mediator, BrowserStorage storage)
{
    private Task? _initialization;

    public SettingsView? Settings { get; private set; }

    public bool IsReady => Settings is not null;

    /// <summary>Raised when the settings changed, here or in another tab.</summary>
    public event Action? Changed;

    /// <summary>Raised when routines, TODOs or timers changed outside of the current page (another tab, an undo).</summary>
    public event Action? DataChanged;

    public Task InitializeAsync() => _initialization ??= InitializeCoreAsync();

    public void NotifyDataChanged() => DataChanged?.Invoke();

    public void Apply(SettingsView settings)
    {
        Settings = settings;
        Changed?.Invoke();
    }

    private async Task InitializeCoreAsync()
    {
        Settings = await mediator.Send(new InitializeAppCommand());
        storage.ExternallyChanged += OnExternallyChanged;
        await storage.WatchAsync();
        Changed?.Invoke();
    }

    private async void OnExternallyChanged()
    {
        try
        {
            Apply(await mediator.Send(new GetSettingsQuery()));
            NotifyDataChanged();
        }
        catch (InvalidOperationException)
        {
            // The page is shutting down.
        }
    }
}
