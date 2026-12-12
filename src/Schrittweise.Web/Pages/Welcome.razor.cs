using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Startup;

namespace Schrittweise.Web.Pages;

/// <summary>First start: explains the three parts and fills the app with examples.</summary>
public partial class Welcome
{
    private bool _busy;

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override void OnInitialized()
    {
        if (State.Settings is { OnboardingCompleted: true })
        {
            Navigation.NavigateTo("", replace: true);
        }
    }

    private async Task StartAsync()
    {
        _busy = true;
        State.Apply(await Mediator.Send(new CompleteOnboardingCommand(AddSampleData: true)));
        Navigation.NavigateTo("", replace: true);
    }
}
