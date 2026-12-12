using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Shows the current message of the <see cref="SnackbarService"/> where the page places it.</summary>
public partial class Snackbar : IDisposable
{
    [Inject]
    private SnackbarService Service { get; set; } = default!;

    protected override void OnInitialized() => Service.Changed += OnChanged;

    public void Dispose() => Service.Changed -= OnChanged;

    private void OnChanged() => InvokeAsync(StateHasChanged);
}
