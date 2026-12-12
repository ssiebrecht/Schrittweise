using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;

namespace Schrittweise.Web.Components;

/// <summary>One routine on the day's timeline: time, rail with node, card.</summary>
public partial class TimelineRow
{
    [Parameter, EditorRequired]
    public TimelineEntry Entry { get; set; } = default!;

    [Parameter]
    public EventCallback<TimelineEntry> OnSkip { get; set; }

    [Parameter]
    public EventCallback<TimelineEntry> OnUndoSkip { get; set; }

    private string StatusName => Entry.Status.ToString().ToLowerInvariant();

    private string DetailHref => $"routinen/{Entry.RoutineId}";

    private string FocusHref => $"fokus/routine/{Entry.RoutineId}";

    private string ProgressText => $"{Entry.DoneCount} von {Entry.StepCount} {German.StepsDative(Entry.StepCount)}";

    private string DoneText => Entry.DoneCount == Entry.StepCount
        ? Entry.StepCount == 1 ? "Der Schritt ist erledigt" : $"Alle {Entry.StepCount} Schritte erledigt"
        : $"{ProgressText} erledigt";

    private static string LineClass(bool exists, bool active) => !exists ? "none" : active ? "active" : "";
}
