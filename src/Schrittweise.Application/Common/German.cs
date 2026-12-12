using System.Globalization;

namespace Schrittweise.Application.Common;

/// <summary>
/// German texts for dates, weekdays and counts. Built in so the app can run with
/// invariant globalization (smaller download, no ICU data).
/// </summary>
public static class German
{
    /// <summary>Monday first, as in German calendars.</summary>
    public static readonly IReadOnlyList<DayOfWeek> Week =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    private static readonly string[] DayNames =
        ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"];

    private static readonly string[] DayShortNames = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"];

    private static readonly string[] MonthNames =
    [
        "Januar", "Februar", "März", "April", "Mai", "Juni",
        "Juli", "August", "September", "Oktober", "November", "Dezember",
    ];

    public static string DayName(DayOfWeek day) => DayNames[(int)day];

    public static string DayShort(DayOfWeek day) => DayShortNames[(int)day];

    /// <summary>"Freitag, 11. Dezember"</summary>
    public static string LongDate(DateOnly date) =>
        $"{DayName(date.DayOfWeek)}, {date.Day}. {MonthNames[date.Month - 1]}";

    /// <summary>"11. Dezember"</summary>
    public static string DayAndMonth(DateOnly date) => $"{date.Day}. {MonthNames[date.Month - 1]}";

    /// <summary>"Heute", "Morgen" or the weekday name.</summary>
    public static string RelativeDay(DateOnly date, DateOnly today) =>
        (date.DayNumber - today.DayNumber) switch
        {
            0 => "Heute",
            1 => "Morgen",
            _ => DayName(date.DayOfWeek),
        };

    /// <summary>"07:00"</summary>
    public static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>"37 Min"</summary>
    public static string Minutes(int minutes) => $"{minutes} Min";

    /// <summary>"16:30" or "1:02:05" for a countdown.</summary>
    public static string Countdown(TimeSpan span)
    {
        var totalSeconds = (long)Math.Ceiling(Math.Max(0, span.TotalSeconds));
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;
        return hours > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{seconds:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes:00}:{seconds:00}");
    }

    /// <summary>"18 Minuten 24 Sekunden", "1 Minute", "1 Stunde 5 Minuten": for screen readers.</summary>
    public static string Spoken(TimeSpan span, bool roundUp = true)
    {
        var seconds = Math.Max(0, span.TotalSeconds);
        var totalSeconds = (long)(roundUp ? Math.Ceiling(seconds) : Math.Floor(seconds));
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var rest = totalSeconds % 60;

        var parts = new List<string>(3);
        if (hours > 0)
        {
            parts.Add(hours == 1 ? "1 Stunde" : $"{hours} Stunden");
        }

        if (minutes > 0)
        {
            parts.Add(minutes == 1 ? "1 Minute" : $"{minutes} Minuten");
        }

        if (rest > 0 || parts.Count == 0)
        {
            parts.Add(rest == 1 ? "1 Sekunde" : $"{rest} Sekunden");
        }

        return string.Join(' ', parts);
    }

    /// <summary>Elapsed time, rounded down: used for overtime.</summary>
    public static string Elapsed(TimeSpan span)
    {
        var totalSeconds = (long)Math.Floor(Math.Max(0, span.TotalSeconds));
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;
        return hours > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{seconds:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes:00}:{seconds:00}");
    }

    /// <summary>"1 Schritt", "4 Schritte"</summary>
    public static string Steps(int count) => count == 1 ? "1 Schritt" : $"{count} Schritte";

    /// <summary>Dative plural for "1 von 4 Schritten".</summary>
    public static string StepsDative(int count) => count == 1 ? "Schritt" : "Schritten";

    /// <summary>"Jeden Tag", "Montag bis Freitag", "Am Wochenende", "Samstag", "Dienstag und Donnerstag", "Mo, Mi, Fr"</summary>
    public static string ScheduleText(IReadOnlySet<DayOfWeek> days)
    {
        var ordered = Week.Where(days.Contains).ToList();
        if (ordered.Count == 7)
        {
            return "Jeden Tag";
        }

        if (ordered.Count == 5 && !days.Contains(DayOfWeek.Saturday) && !days.Contains(DayOfWeek.Sunday))
        {
            return "Montag bis Freitag";
        }

        if (ordered.Count == 2 && days.Contains(DayOfWeek.Saturday) && days.Contains(DayOfWeek.Sunday))
        {
            return "Am Wochenende";
        }

        return ordered.Count switch
        {
            1 => DayName(ordered[0]),
            2 => $"{DayName(ordered[0])} und {DayName(ordered[1])}",
            _ => string.Join(", ", ordered.Select(DayShort)),
        };
    }
}
