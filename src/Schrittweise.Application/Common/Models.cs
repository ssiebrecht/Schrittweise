using Schrittweise.Domain.Common;

namespace Schrittweise.Application.Common;

/// <summary>A step as edited in a form. <see cref="Id"/> is null for new steps.</summary>
public sealed record StepInput(Guid? Id, string Title, int? Minutes)
{
    public StepDraft ToDraft() => new(Id is { } id ? new StepId(id) : null, Title, Minutes);
}

/// <summary>A step as shown in a checklist.</summary>
public sealed record StepItem(Guid Id, string Title, int? Minutes, StepState State);

/// <summary>Returned when something was deleted, so the UI can offer "Rückgängig".</summary>
public sealed record DeletedItem(Guid Id, string Name);

internal static class StepInputExtensions
{
    public static IReadOnlyList<StepDraft> ToDrafts(this IEnumerable<StepInput> steps) =>
        steps.Select(s => s.ToDraft()).ToList();
}
