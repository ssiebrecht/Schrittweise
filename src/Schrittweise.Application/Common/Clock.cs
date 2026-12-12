namespace Schrittweise.Application.Common;

public static class Clock
{
    public static DateTimeOffset Now(this TimeProvider time) => time.GetLocalNow();

    public static DateOnly Today(this TimeProvider time) => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    public static TimeOnly TimeOfDay(this TimeProvider time) => TimeOnly.FromDateTime(time.GetLocalNow().DateTime);
}
