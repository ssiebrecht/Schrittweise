using ErrorOr;

namespace Schrittweise.Domain.Routines;

/// <summary>When a routine is due: a time of day on a set of weekdays.</summary>
public sealed record Schedule
{
    private Schedule(TimeOnly time, IReadOnlySet<DayOfWeek> days)
    {
        Time = time;
        Days = days;
    }

    public TimeOnly Time { get; }

    public IReadOnlySet<DayOfWeek> Days { get; }

    public static ErrorOr<Schedule> Create(TimeOnly time, IEnumerable<DayOfWeek> days)
    {
        var set = days.Where(Enum.IsDefined).ToHashSet();
        if (set.Count == 0)
        {
            return RoutineErrors.NoWeekdays;
        }

        // Minutes only: a routine at 07:00:31 is a routine at 07:00.
        return new Schedule(new TimeOnly(time.Hour, time.Minute), set);
    }

    public bool IsOn(DateOnly date) => Days.Contains(date.DayOfWeek);

    public bool Equals(Schedule? other) =>
        other is not null && other.Time == Time && other.Days.SetEquals(Days);

    public override int GetHashCode() =>
        HashCode.Combine(Time, Days.Aggregate(0, (acc, d) => acc | (1 << (int)d)));
}
