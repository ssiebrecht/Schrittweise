using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;

namespace Schrittweise.Application.Routines;

public sealed record RoutineTemplate(
    string Key,
    string Name,
    TimeOnly Time,
    IReadOnlyList<DayOfWeek> Days,
    string Summary,
    IReadOnlyList<StepInput> Steps);

/// <summary>Ready-made routines for "Oder mit einer Vorlage starten" and the sample data.</summary>
public static class RoutineTemplates
{
    private static readonly DayOfWeek[] EveryDay = [.. German.Week];

    private static readonly DayOfWeek[] Weekdays =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    public static readonly RoutineTemplate Morning = new(
        "morgen",
        "Morgenroutine",
        new TimeOnly(7, 0),
        EveryDay,
        "5 Schritte: Aufstehen, Wasser trinken, Medikamente, Duschen, Frühstück",
        [
            Step("Aufstehen", 5),
            Step("Wasser trinken", 3),
            Step("Medikamente", 2),
            Step("Duschen", 15),
            Step("Frühstück", 20),
        ]);

    public static readonly RoutineTemplate Noon = new(
        "mittag",
        "Mittagsroutine",
        new TimeOnly(12, 30),
        Weekdays,
        "4 Schritte: Essen warm machen, in Ruhe essen, Medikamente, frische Luft",
        [
            Step("Essen warm machen", 5),
            Step("In Ruhe essen", 20),
            Step("Medikamente nehmen", 2),
            Step("Kurz an die frische Luft", 10),
        ]);

    public static readonly RoutineTemplate Evening = new(
        "abend",
        "Abendroutine",
        new TimeOnly(21, 30),
        EveryDay,
        "4 Schritte: Aufräumen, Zähne putzen, Handy weglegen, Licht aus",
        [
            Step("Aufräumen", 10),
            Step("Zähne putzen", 3),
            Step("Handy weglegen", 2),
            Step("Licht aus", 5),
        ]);

    public static readonly RoutineTemplate Cleaning = new(
        "putzen",
        "Wohnung putzen",
        new TimeOnly(10, 0),
        [DayOfWeek.Saturday],
        "3 Schritte: Aufräumen, Staubsaugen, Bad",
        [
            Step("Aufräumen", 20),
            Step("Staubsaugen", 20),
            Step("Bad", 20),
        ]);

    /// <summary>Only used for the sample data, not offered as a template.</summary>
    public static readonly RoutineTemplate WeeklyPlanning = new(
        "woche",
        "Woche planen",
        new TimeOnly(18, 0),
        [DayOfWeek.Sunday],
        "3 Schritte: Kalender ansehen, Termine eintragen, Einkaufsliste schreiben",
        [
            Step("Kalender ansehen", 10),
            Step("Termine eintragen", 10),
            Step("Einkaufsliste schreiben", 10),
        ]);

    public static readonly IReadOnlyList<RoutineTemplate> Offered = [Morning, Noon, Evening, Cleaning];

    public static RoutineTemplate? Find(string? key) =>
        Offered.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase));

    private static StepInput Step(string title, int minutes) => new(null, title, minutes);

    internal static FocusMode DefaultFocusMode => FocusMode.StepByStep;
}
