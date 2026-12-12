namespace Schrittweise.Web.Services;

public sealed record SnackbarMessage(long Id, string Text, string? ActionLabel, Func<Task>? Action);

/// <summary>Short confirmations with an optional action, e.g. "Mittagsroutine gelöscht · Rückgängig".</summary>
public sealed class SnackbarService
{
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(8);

    private long _nextId;

    public SnackbarMessage? Current { get; private set; }

    public event Action? Changed;

    public void Show(string text, string? actionLabel = null, Func<Task>? action = null, TimeSpan? duration = null)
    {
        var message = new SnackbarMessage(++_nextId, text, actionLabel, action);
        Current = message;
        Changed?.Invoke();
        _ = HideLaterAsync(message.Id, duration ?? DefaultDuration);
    }

    public async Task RunActionAsync()
    {
        var message = Current;
        Hide();
        if (message?.Action is not null)
        {
            await message.Action();
        }
    }

    public void Hide()
    {
        if (Current is null)
        {
            return;
        }

        Current = null;
        Changed?.Invoke();
    }

    private async Task HideLaterAsync(long id, TimeSpan duration)
    {
        await Task.Delay(duration);
        if (Current?.Id == id)
        {
            Hide();
        }
    }
}
