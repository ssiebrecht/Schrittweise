using Microsoft.JSInterop;

namespace Schrittweise.Infrastructure.Browser;

/// <summary>Loads the JS module with the browser APIs once and calls into it.</summary>
public sealed class BrowserInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./_content/Schrittweise.Infrastructure/browser.js";

    private readonly SemaphoreSlim _lock = new(1, 1);
    private IJSObjectReference? _module;

    public async ValueTask<IJSObjectReference> ModuleAsync()
    {
        if (_module is not null)
        {
            return _module;
        }

        await _lock.WaitAsync();
        try
        {
            // Callers catch JSException around ModuleAsync and their own calls.
#pragma warning disable BL0016
            return _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
#pragma warning restore BL0016
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Page is gone.
            }
        }

        _lock.Dispose();
    }
}
