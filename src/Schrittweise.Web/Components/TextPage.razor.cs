using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>A page of running text, such as Datenschutz and Impressum.</summary>
public partial class TextPage
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Inject]
    private AppState State { get; set; } = default!;

    /// <summary>Back to where these pages are linked from: the welcome screen or the settings.</summary>
    private bool FromWelcome => State.Settings is not { OnboardingCompleted: true };

    private string BackHref => FromWelcome ? "willkommen" : "einstellungen";

    private string BackLabel => FromWelcome ? "Zurück zum Start" : "Zurück zu den Einstellungen";
}
