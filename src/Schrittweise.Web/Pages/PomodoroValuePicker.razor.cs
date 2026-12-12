using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Settings;

namespace Schrittweise.Web.Pages;

/// <summary>Choose one Pomodoro value: focus phase, short break, long break or phases per round.</summary>
public partial class PomodoroValuePicker
{
    private PomodoroFieldView? _view;
    private bool _notFound;
    private string? _error;

    /// <summary>"fokusphase", "kurze-pause", "lange-pause" or "lange-pause-nach".</summary>
    [Parameter]
    public string Slug { get; set; } = "";

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    private PomodoroField? Field => Slug.ToLowerInvariant() switch
    {
        "fokusphase" => PomodoroField.Focus,
        "kurze-pause" => PomodoroField.ShortBreak,
        "lange-pause" => PomodoroField.LongBreak,
        "lange-pause-nach" => PomodoroField.LongBreakAfter,
        _ => null,
    };

    protected override async Task OnParametersSetAsync()
    {
        _error = null;
        if (Field is not { } field)
        {
            _notFound = true;
            _view = null;
            return;
        }

        _notFound = false;
        _view = await Mediator.Send(new GetPomodoroFieldQuery(field));
    }

    private async Task SelectAsync(int value)
    {
        if (Field is not { } field)
        {
            return;
        }

        var result = await Mediator.Send(new SetPomodoroValueCommand(field, value));
        if (result.IsError)
        {
            _error = result.FirstError.Description;
            return;
        }

        _error = null;
        State.Apply(result.Value);
        _view = await Mediator.Send(new GetPomodoroFieldQuery(field));
    }
}
