using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Application.Reminders;
using Schrittweise.Infrastructure.Browser;

namespace Schrittweise.Web.Services;

/// <summary>
/// Browser stand-in for the phone's reminders: while Schrittweise is open in a tab it checks
/// every 30 seconds for routines whose time has come, shows a browser notification when the
/// tab is in the background and an in-app banner ("Starten" / "In 10 Minuten").
/// </summary>
public sealed class ReminderScheduler(IMediator mediator, IBrowserNotifications notifications, TimeProvider time) : IDisposable
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan SnoozeTime = TimeSpan.FromMinutes(10);

    private readonly HashSet<string> _handled = [];
    private readonly HashSet<string> _notified = [];
    private readonly Dictionary<string, DateTimeOffset> _snoozedUntil = [];
    private PeriodicTimer? _timer;

    public DueReminder? Current { get; private set; }

    public event Action? Changed;

    public void Start()
    {
        if (_timer is not null)
        {
            return;
        }

        _timer = new PeriodicTimer(CheckInterval);
        _ = RunAsync(_timer);
    }

    public async Task CheckNowAsync()
    {
        IReadOnlyList<DueReminder> due;
        try
        {
            due = await mediator.Send(new GetDueRemindersQuery());
        }
        catch (InvalidOperationException)
        {
            return;
        }

        var now = time.Now();
        var next = due.FirstOrDefault(r =>
            !_handled.Contains(KeyOf(r)) &&
            (!_snoozedUntil.TryGetValue(KeyOf(r), out var until) || until <= now));

        if (next is not null && _notified.Add(NotificationKeyOf(next)) && await notifications.IsPageHiddenAsync())
        {
            await notifications.ShowAsync(next.Name, next.Body, $"routine-{next.RoutineId}");
        }

        if (next != Current)
        {
            Current = next;
            Changed?.Invoke();
        }
    }

    /// <summary>"In 10 Minuten".</summary>
    public void Snooze()
    {
        if (Current is not { } reminder)
        {
            return;
        }

        _snoozedUntil[KeyOf(reminder)] = time.Now() + SnoozeTime;
        Current = null;
        Changed?.Invoke();
    }

    /// <summary>The routine was started or opened: no more reminders for it today.</summary>
    public void MarkHandled(Guid routineId)
    {
        _handled.Add(KeyOf(routineId, time.Today()));
        if (Current?.RoutineId == routineId)
        {
            Current = null;
            Changed?.Invoke();
        }
    }

    public void Dispose() => _timer?.Dispose();

    private async Task RunAsync(PeriodicTimer timer)
    {
        await CheckNowAsync();
        while (await timer.WaitForNextTickAsync())
        {
            await CheckNowAsync();
        }
    }

    private string NotificationKeyOf(DueReminder reminder) =>
        _snoozedUntil.TryGetValue(KeyOf(reminder), out var until)
            ? $"{KeyOf(reminder)}|{until:O}"
            : KeyOf(reminder);

    private static string KeyOf(DueReminder reminder) => KeyOf(reminder.RoutineId, reminder.Date);

    private static string KeyOf(Guid routineId, DateOnly date) => $"{routineId}|{date.DayNumber}";
}
