using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Application.Settings;

public sealed record SettingsView(
    FontSize FontSize,
    bool RemindersEnabled,
    int FocusMinutes,
    int ShortBreakMinutes,
    int LongBreakMinutes,
    int LongBreakAfter,
    bool OnboardingCompleted,
    bool NotificationPromptShown)
{
    public static SettingsView From(UserSettings settings) => new(
        settings.FontSize,
        settings.RemindersEnabled,
        settings.Pomodoro.FocusMinutes,
        settings.Pomodoro.ShortBreakMinutes,
        settings.Pomodoro.LongBreakMinutes,
        settings.Pomodoro.LongBreakAfter,
        settings.OnboardingCompleted,
        settings.NotificationPromptShown);

    /// <summary>Factor for all font sizes: "Wie im System" follows the browser setting.</summary>
    public double FontScale => FontSize switch
    {
        FontSize.Large => 1.15,
        FontSize.ExtraLarge => 1.3,
        _ => 1.0,
    };
}

public sealed record GetSettingsQuery : IRequest<SettingsView>;

internal sealed class GetSettingsHandler(ISettingsRepository settings) : IRequestHandler<GetSettingsQuery, SettingsView>
{
    public async Task<SettingsView> Handle(GetSettingsQuery request, CancellationToken cancellationToken) =>
        SettingsView.From(await settings.GetAsync(cancellationToken));
}

public sealed record SetFontSizeCommand(FontSize FontSize) : IRequest<SettingsView>;

internal sealed class SetFontSizeHandler(ISettingsRepository settings) : IRequestHandler<SetFontSizeCommand, SettingsView>
{
    public async Task<SettingsView> Handle(SetFontSizeCommand request, CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);
        current.ChangeFontSize(request.FontSize);
        await settings.SaveAsync(current, cancellationToken);
        return SettingsView.From(current);
    }
}

public sealed record SetRemindersEnabledCommand(bool Enabled) : IRequest<SettingsView>;

internal sealed class SetRemindersEnabledHandler(ISettingsRepository settings) : IRequestHandler<SetRemindersEnabledCommand, SettingsView>
{
    public async Task<SettingsView> Handle(SetRemindersEnabledCommand request, CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);
        current.SetRemindersEnabled(request.Enabled);
        current.MarkNotificationPromptShown();
        await settings.SaveAsync(current, cancellationToken);
        return SettingsView.From(current);
    }
}

public enum PomodoroField
{
    Focus,
    ShortBreak,
    LongBreak,
    LongBreakAfter,
}

public sealed record PomodoroOption(int Value, string Label, bool IsSelected);

public sealed record PomodoroFieldView(PomodoroField Field, string Title, string Hint, IReadOnlyList<PomodoroOption> Options);

public sealed record GetPomodoroFieldQuery(PomodoroField Field) : IRequest<PomodoroFieldView>;

internal sealed class GetPomodoroFieldHandler(ISettingsRepository settings) : IRequestHandler<GetPomodoroFieldQuery, PomodoroFieldView>
{
    public async Task<PomodoroFieldView> Handle(GetPomodoroFieldQuery request, CancellationToken cancellationToken)
    {
        var pomodoro = (await settings.GetAsync(cancellationToken)).Pomodoro;
        var (title, hint, options, current, unit) = request.Field switch
        {
            PomodoroField.ShortBreak => ("Kurze Pause", "Die Pause nach jeder Fokusphase.", PomodoroSettings.ShortBreakOptions, pomodoro.ShortBreakMinutes, "Min"),
            PomodoroField.LongBreak => ("Lange Pause", "Die Pause nach einer ganzen Runde.", PomodoroSettings.LongBreakOptions, pomodoro.LongBreakMinutes, "Min"),
            PomodoroField.LongBreakAfter => ("Lange Pause nach", "So viele Fokusphasen hat eine Runde.", PomodoroSettings.LongBreakAfterOptions, pomodoro.LongBreakAfter, "Fokusphasen"),
            _ => ("Fokusphase", "So lange arbeitest du am Stück.", PomodoroSettings.FocusOptions, pomodoro.FocusMinutes, "Min"),
        };

        return new PomodoroFieldView(
            request.Field,
            title,
            hint,
            options.Select(v => new PomodoroOption(v, $"{v} {unit}", v == current)).ToList());
    }
}

public sealed record SetPomodoroValueCommand(PomodoroField Field, int Value) : IRequest<ErrorOr<SettingsView>>;

internal sealed class SetPomodoroValueHandler(ISettingsRepository settings) : IRequestHandler<SetPomodoroValueCommand, ErrorOr<SettingsView>>
{
    public async Task<ErrorOr<SettingsView>> Handle(SetPomodoroValueCommand request, CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);
        var p = current.Pomodoro;
        var result = request.Field switch
        {
            PomodoroField.ShortBreak => current.ChangePomodoro(p.FocusMinutes, request.Value, p.LongBreakMinutes, p.LongBreakAfter),
            PomodoroField.LongBreak => current.ChangePomodoro(p.FocusMinutes, p.ShortBreakMinutes, request.Value, p.LongBreakAfter),
            PomodoroField.LongBreakAfter => current.ChangePomodoro(p.FocusMinutes, p.ShortBreakMinutes, p.LongBreakMinutes, request.Value),
            _ => current.ChangePomodoro(request.Value, p.ShortBreakMinutes, p.LongBreakMinutes, p.LongBreakAfter),
        };

        if (result.IsError)
        {
            return result.Errors;
        }

        await settings.SaveAsync(current, cancellationToken);
        return SettingsView.From(current);
    }
}

public sealed record MarkNotificationPromptShownCommand : IRequest<SettingsView>;

internal sealed class MarkNotificationPromptShownHandler(ISettingsRepository settings)
    : IRequestHandler<MarkNotificationPromptShownCommand, SettingsView>
{
    public async Task<SettingsView> Handle(MarkNotificationPromptShownCommand request, CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);
        current.MarkNotificationPromptShown();
        await settings.SaveAsync(current, cancellationToken);
        return SettingsView.From(current);
    }
}
