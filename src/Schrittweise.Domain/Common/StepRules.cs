using ErrorOr;

namespace Schrittweise.Domain.Common;

/// <summary>Shared validation for names and step lists of routines and TODOs.</summary>
internal static class StepRules
{
    public const int MaxNameLength = 60;
    public const int MaxStepTitleLength = 80;
    public const int MaxSteps = 30;
    public const int MinStepMinutes = 1;
    public const int MaxStepMinutes = 240;

    public static string NormalizeName(string? name) => (name ?? string.Empty).Trim();

    public static void ValidateName(string aggregate, string name, string requiredMessage, List<Error> errors)
    {
        if (name.Length == 0)
        {
            errors.Add(Error.Validation($"{aggregate}.Name.Required", requiredMessage));
        }
        else if (name.Length > MaxNameLength)
        {
            errors.Add(Error.Validation(
                $"{aggregate}.Name.TooLong",
                $"Der Name darf höchstens {MaxNameLength} Zeichen lang sein."));
        }
    }

    public static void ValidateSteps(string aggregate, IReadOnlyList<StepDraft> steps, bool durationRequired, List<Error> errors)
    {
        if (steps.Count == 0)
        {
            errors.Add(Error.Validation($"{aggregate}.Steps.Empty", "Füge mindestens einen Schritt hinzu."));
            return;
        }

        if (steps.Count > MaxSteps)
        {
            errors.Add(Error.Validation($"{aggregate}.Steps.TooMany", $"Es gehen höchstens {MaxSteps} Schritte."));
        }

        if (steps.Any(s => string.IsNullOrWhiteSpace(s.Title)))
        {
            errors.Add(Error.Validation($"{aggregate}.Steps.TitleRequired", "Jeder Schritt braucht einen Namen."));
        }

        if (steps.Any(s => s.Title is { Length: > MaxStepTitleLength }))
        {
            errors.Add(Error.Validation(
                $"{aggregate}.Steps.TitleTooLong",
                $"Ein Schritt darf höchstens {MaxStepTitleLength} Zeichen lang sein."));
        }

        if (durationRequired && steps.Any(s => s.DurationMinutes is null or < MinStepMinutes or > MaxStepMinutes))
        {
            errors.Add(Error.Validation(
                $"{aggregate}.Steps.Duration",
                $"Gib für jeden Schritt {MinStepMinutes} bis {MaxStepMinutes} Minuten an."));
        }
        else if (!durationRequired && steps.Any(s => s.DurationMinutes is < MinStepMinutes or > MaxStepMinutes))
        {
            errors.Add(Error.Validation(
                $"{aggregate}.Steps.Duration",
                $"Minuten müssen zwischen {MinStepMinutes} und {MaxStepMinutes} liegen."));
        }
    }
}
