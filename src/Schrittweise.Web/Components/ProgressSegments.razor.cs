using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>One bar per step: teal when done, grey when open. Purely visual, the text says the same.</summary>
public partial class ProgressSegments
{
    [Parameter, EditorRequired]
    public IReadOnlyList<StepState> States { get; set; } = [];

    /// <summary>8 px bars on detail screens instead of 6 px on cards.</summary>
    [Parameter]
    public bool Large { get; set; }

    /// <summary>The whole routine is done: calmer grey-teal bars.</summary>
    [Parameter]
    public bool Muted { get; set; }

    private string ClassFor(StepState state) => state switch
    {
        StepState.Open => "open",
        _ when Muted => "muted",
        _ => "done",
    };
}
