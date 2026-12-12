using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>"Abbrechen" (and "Löschen" when editing) above the form title.</summary>
public partial class FormHeader
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter, EditorRequired]
    public string CancelHref { get; set; } = "";

    [Parameter]
    public EventCallback OnDelete { get; set; }
}
