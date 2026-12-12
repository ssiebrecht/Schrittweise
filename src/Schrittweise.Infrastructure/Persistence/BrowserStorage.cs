using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.JSInterop;
using Schrittweise.Infrastructure.Browser;

namespace Schrittweise.Infrastructure.Persistence;

/// <summary>Reads and writes JSON documents in localStorage.</summary>
public sealed class BrowserStorage(BrowserInterop interop) : IDisposable
{
    public const string Prefix = "schrittweise.";

    private DotNetObjectReference<BrowserStorage>? _selfReference;

    /// <summary>Raised when another tab changed the stored data.</summary>
    public event Action? ExternallyChanged;

    /// <summary>False when the browser refused to store data (e.g. storage full or blocked).</summary>
    public bool LastWriteSucceeded { get; private set; } = true;

    public async Task<T?> ReadAsync<T>(string key, JsonTypeInfo<T> typeInfo)
        where T : class
    {
        string? json;
        try
        {
            var module = await interop.ModuleAsync();
            json = await module.InvokeAsync<string?>("storageGet", Prefix + key);
        }
        catch (JSException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(json, typeInfo);
        }
        catch (JsonException)
        {
            // Unreadable data is treated as missing instead of breaking the app.
            return null;
        }
    }

    public async Task WriteAsync<T>(string key, T value, JsonTypeInfo<T> typeInfo)
    {
        try
        {
            var module = await interop.ModuleAsync();
            LastWriteSucceeded = await module.InvokeAsync<bool>("storageSet", Prefix + key, JsonSerializer.Serialize(value, typeInfo));
        }
        catch (JSException)
        {
            LastWriteSucceeded = false;
        }
    }

    public async Task WatchAsync()
    {
        try
        {
            var module = await interop.ModuleAsync();
            _selfReference ??= DotNetObjectReference.Create(this);
            await module.InvokeVoidAsync("watchStorage", _selfReference, Prefix);
        }
        catch (JSException)
        {
            // Without the storage event, other tabs are simply not followed.
        }
    }

    [JSInvokable]
    public void OnStorageChanged(string? key) => ExternallyChanged?.Invoke();

    public void Dispose() => _selfReference?.Dispose();
}
