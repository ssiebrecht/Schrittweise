using Microsoft.JSInterop;

namespace Schrittweise.Infrastructure.Browser;

public enum NotificationPermission
{
    /// <summary>Not asked yet.</summary>
    Default,
    Granted,

    /// <summary>Blocked in the browser's site settings ("Im System ausgeschaltet").</summary>
    Denied,

    /// <summary>The browser has no notifications at all.</summary>
    Unsupported,
}

/// <summary>Web Notifications: they only appear while Schrittweise is open in a tab.</summary>
public interface IBrowserNotifications
{
    ValueTask<NotificationPermission> GetPermissionAsync();

    ValueTask<NotificationPermission> RequestPermissionAsync();

    ValueTask<bool> ShowAsync(string title, string body, string tag);

    ValueTask<bool> IsPageHiddenAsync();
}

internal sealed class BrowserNotifications(BrowserInterop interop) : IBrowserNotifications
{
    public async ValueTask<NotificationPermission> GetPermissionAsync()
    {
        try
        {
            var module = await interop.ModuleAsync();
            return Parse(await module.InvokeAsync<string>("notificationPermission"));
        }
        catch (JSException)
        {
            return NotificationPermission.Unsupported;
        }
    }

    public async ValueTask<NotificationPermission> RequestPermissionAsync()
    {
        try
        {
            var module = await interop.ModuleAsync();
            return Parse(await module.InvokeAsync<string>("requestNotificationPermission"));
        }
        catch (JSException)
        {
            return NotificationPermission.Unsupported;
        }
    }

    public async ValueTask<bool> ShowAsync(string title, string body, string tag)
    {
        try
        {
            var module = await interop.ModuleAsync();
            return await module.InvokeAsync<bool>("showNotification", title, body, tag);
        }
        catch (JSException)
        {
            return false;
        }
    }

    public async ValueTask<bool> IsPageHiddenAsync()
    {
        try
        {
            var module = await interop.ModuleAsync();
            return await module.InvokeAsync<bool>("isPageHidden");
        }
        catch (JSException)
        {
            return false;
        }
    }

    private static NotificationPermission Parse(string? value) => value switch
    {
        "granted" => NotificationPermission.Granted,
        "denied" => NotificationPermission.Denied,
        "default" => NotificationPermission.Default,
        _ => NotificationPermission.Unsupported,
    };
}
