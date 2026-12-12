using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Settings;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Web.Pages;

/// <summary>Font size for the whole app, with a live preview.</summary>
public partial class FontSizeSettings : IDisposable
{
    private static readonly IReadOnlyList<StepState> PreviewStates =
        [StepState.Done, StepState.Open, StepState.Open, StepState.Open];

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    private FontSize Current => State.Settings?.FontSize ?? FontSize.System;

    protected override void OnInitialized() => State.Changed += OnStateChanged;

    public void Dispose() => State.Changed -= OnStateChanged;

    private void OnStateChanged() => InvokeAsync(StateHasChanged);

    private async Task SelectAsync(FontSize size) => State.Apply(await Mediator.Send(new SetFontSizeCommand(size)));
}
