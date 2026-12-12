using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Focus timer "Pomodoro": focus phases and breaks, with the steps as a checklist.</summary>
public partial class PomodoroFocusView
{
    [Parameter, EditorRequired]
    public FocusState State { get; set; } = default!;

    [Parameter]
    public EventCallback OnPause { get; set; }

    [Parameter]
    public EventCallback OnResume { get; set; }

    /// <summary>"Später weiter": stays paused and leaves the timer.</summary>
    [Parameter]
    public EventCallback OnLater { get; set; }

    [Parameter]
    public EventCallback OnSkipBreak { get; set; }

    [Parameter]
    public EventCallback<Guid> OnToggle { get; set; }

    /// <summary>"TODO abschließen" / "Routine abschließen", once every step is ticked off.</summary>
    [Parameter]
    public EventCallback OnFinish { get; set; }

    private string FinishLabel => State.Target.Kind == FocusTargetKind.Routine ? "Routine abschließen" : "TODO abschließen";

    private RingTone Tone => State.IsPaused ? RingTone.Paused : State.IsBreak ? RingTone.Break : RingTone.Focus;

    private string RingWord => State.IsPaused
        ? "Pausiert"
        : State.Phase switch
        {
            PomodoroPhase.ShortBreak => "Pause",
            PomodoroPhase.LongBreak => "Lange Pause",
            _ => "Fokus",
        };

    private string? WordClass => State.IsPaused ? "muted" : State.IsBreak ? "break" : null;

    private string RingLabel
    {
        get
        {
            var rest = $"{German.Spoken(State.Remaining)} von {German.Spoken(State.Duration)}";
            if (State.IsPaused)
            {
                return $"Pausiert bei {rest}";
            }

            return State.Phase switch
            {
                PomodoroPhase.ShortBreak => $"Pause: noch {rest}",
                PomodoroPhase.LongBreak => $"Lange Pause: noch {rest}",
                _ => $"Fokusphase: noch {rest}",
            };
        }
    }

    private string PhaseText
    {
        get
        {
            if (State.IsPaused && !State.AllStepsDone)
            {
                return "Die Zeit steht. Mach weiter, wenn du so weit bist.";
            }

            return State.Phase switch
            {
                PomodoroPhase.ShortBreak =>
                    $"Fokusphase {State.PhaseNumber - 1} geschafft. Danach folgt Phase {State.PhaseNumber} von {State.PhasesPerRound}.",
                PomodoroPhase.LongBreak =>
                    $"Alle {State.PhasesPerRound} Fokusphasen geschafft. Danach beginnt eine neue Runde mit Phase 1.",
                _ => State.PhaseNumber >= State.PhasesPerRound
                    ? $"Fokusphase {State.PhaseNumber} von {State.PhasesPerRound}, dann lange Pause"
                    : $"Fokusphase {State.PhaseNumber} von {State.PhasesPerRound}, dann kurze Pause",
            };
        }
    }
}
