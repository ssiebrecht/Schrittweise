using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;

namespace Schrittweise.Web.Components;

/// <summary>Today and the next six days to look ahead.</summary>
public partial class DayStrip
{
    [Parameter, EditorRequired]
    public IReadOnlyList<DayStripDay> Days { get; set; } = [];

    [Parameter]
    public EventCallback<DateOnly> OnSelect { get; set; }
}
