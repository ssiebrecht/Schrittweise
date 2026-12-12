using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Inline message below a field, e.g. "Gib der Routine einen Namen.".</summary>
public partial class FieldError
{
    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string? Message { get; set; }
}
