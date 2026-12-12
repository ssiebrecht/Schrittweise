using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Settings;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Application.Startup;

/// <summary>
/// Runs once when the app starts: removes what was deleted earlier, forgets old history
/// and stale focus timers.
/// </summary>
public sealed record InitializeAppCommand : IRequest<SettingsView>;

internal sealed class InitializeAppHandler(
    IRoutineRepository routines,
    ITodoRepository todos,
    IFocusSessionRepository sessions,
    ISettingsRepository settings,
    TimeProvider time)
    : IRequestHandler<InitializeAppCommand, SettingsView>
{
    public const int HistoryDays = 30;

    public async Task<SettingsView> Handle(InitializeAppCommand request, CancellationToken cancellationToken)
    {
        var today = time.Today();

        foreach (var routine in await routines.GetAllAsync(cancellationToken))
        {
            if (routine.IsDeleted)
            {
                await routines.RemoveAsync(routine.Id, cancellationToken);
            }
            else if (routine.Days.Any(d => d.Date < today.AddDays(-HistoryDays)))
            {
                routine.PruneDaysBefore(today.AddDays(-HistoryDays));
                await routines.UpdateAsync(routine, cancellationToken);
            }
        }

        foreach (var todo in await todos.GetAllAsync(cancellationToken))
        {
            if (todo.IsDeleted)
            {
                await todos.RemoveAsync(todo.Id, cancellationToken);
            }
        }

        foreach (var session in await sessions.GetAllAsync(cancellationToken))
        {
            var stale = session.IsFinished ||
                        session.Target.Kind == FocusTargetKind.Routine && session.Date != today;
            if (stale)
            {
                await sessions.RemoveAsync(session.Target, cancellationToken);
            }
        }

        return SettingsView.From(await settings.GetAsync(cancellationToken));
    }
}

/// <summary>"Los geht's": finishes the welcome screen and adds the sample data on an empty start.</summary>
public sealed record CompleteOnboardingCommand(bool AddSampleData = true) : IRequest<SettingsView>;

internal sealed class CompleteOnboardingHandler(
    IRoutineRepository routines,
    ITodoRepository todos,
    ISettingsRepository settings,
    TimeProvider time)
    : IRequestHandler<CompleteOnboardingCommand, SettingsView>
{
    public async Task<SettingsView> Handle(CompleteOnboardingCommand request, CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);
        if (!current.OnboardingCompleted && request.AddSampleData)
        {
            var isEmpty = (await routines.GetAllAsync(cancellationToken)).Count == 0 &&
                          (await todos.GetAllAsync(cancellationToken)).Count == 0;
            if (isEmpty)
            {
                foreach (var routine in SampleData.Routines())
                {
                    await routines.AddAsync(routine, cancellationToken);
                }

                foreach (var todo in SampleData.Todos(time.Now()))
                {
                    await todos.AddAsync(todo, cancellationToken);
                }
            }
        }

        current.CompleteOnboarding();
        await settings.SaveAsync(current, cancellationToken);
        return SettingsView.From(current);
    }
}

/// <summary>Example routines and TODOs so the app does not start empty.</summary>
internal static class SampleData
{
    public static IEnumerable<Routine> Routines()
    {
        RoutineTemplate[] templates =
        [
            RoutineTemplates.Morning,
            RoutineTemplates.Noon,
            RoutineTemplates.Evening,
            RoutineTemplates.Cleaning,
            RoutineTemplates.WeeklyPlanning,
        ];

        foreach (var template in templates)
        {
            var routine = Routine.Create(
                template.Name,
                template.Time,
                template.Days,
                remindAtTime: true,
                FocusMode.StepByStep,
                template.Steps.ToDrafts());

            if (!routine.IsError)
            {
                yield return routine.Value;
            }
        }
    }

    public static IEnumerable<Todo> Todos(DateTimeOffset now)
    {
        var laundry = Todo.Create(
            "Wäsche waschen",
            FocusMode.Pomodoro,
            [
                new StepDraft(null, "Wäsche sortieren", null),
                new StepDraft(null, "Maschine anstellen", null),
                new StepDraft(null, "Wäsche aufhängen", null),
                new StepDraft(null, "Zusammenlegen und einräumen", null),
            ],
            now.AddMinutes(-3));

        if (!laundry.IsError)
        {
            laundry.Value.MarkStepDone(laundry.Value.Steps[0].Id);
            laundry.Value.MarkStepDone(laundry.Value.Steps[1].Id);
            yield return laundry.Value;
        }

        var parcel = Todo.Create(
            "Paket zur Post bringen",
            FocusMode.Pomodoro,
            [
                new StepDraft(null, "Paket packen", null),
                new StepDraft(null, "Etikett ausdrucken", null),
                new StepDraft(null, "Zur Post bringen", null),
            ],
            now.AddMinutes(-2));

        if (!parcel.IsError)
        {
            yield return parcel.Value;
        }

        var trash = Todo.Create(
            "Müll rausbringen",
            FocusMode.Pomodoro,
            [
                new StepDraft(null, "Müll einsammeln", null),
                new StepDraft(null, "Rausbringen", null),
            ],
            now.AddMinutes(-1));

        if (!trash.IsError)
        {
            foreach (var step in trash.Value.Steps)
            {
                trash.Value.MarkStepDone(step.Id);
            }

            trash.Value.Complete(now);
            yield return trash.Value;
        }
    }
}
