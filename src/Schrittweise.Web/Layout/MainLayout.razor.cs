using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Schrittweise.Web.Layout;

/// <summary>
/// The phone frame around every screen. Loads the settings once, applies the font size
/// and sends first-time visitors to the welcome screen.
/// </summary>
public partial class MainLayout : IDisposable
{
    /// <summary>Pages that are reachable before the welcome screen was completed.</summary>
    private static readonly string[] OpenWithoutOnboarding = ["willkommen", "datenschutz", "impressum"];

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private ReminderScheduler Reminders { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private string ScaleText => (State.Settings?.FontScale ?? 1).ToString(CultureInfo.InvariantCulture);

    private bool MustOnboard => State.Settings is { OnboardingCompleted: false } && !IsOpenWithoutOnboarding();

    protected override async Task OnInitializedAsync()
    {
        State.Changed += OnStateChanged;
        Navigation.LocationChanged += OnLocationChanged;
        await State.InitializeAsync();
        Reminders.Start();
        RedirectIfNeeded();
    }

    public void Dispose()
    {
        State.Changed -= OnStateChanged;
        Navigation.LocationChanged -= OnLocationChanged;
    }

    private void OnStateChanged() => InvokeAsync(() =>
    {
        RedirectIfNeeded();
        StateHasChanged();
    });

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => RedirectIfNeeded();

    private void RedirectIfNeeded()
    {
        if (MustOnboard)
        {
            Navigation.NavigateTo("willkommen", replace: true);
        }
    }

    private bool IsOpenWithoutOnboarding()
    {
        var path = Navigation.ToBaseRelativePath(Navigation.Uri).Split('?', '#')[0].TrimEnd('/');
        return OpenWithoutOnboarding.Contains(path, StringComparer.OrdinalIgnoreCase);
    }
}
