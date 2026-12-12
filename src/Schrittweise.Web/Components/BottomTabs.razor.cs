using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

public enum AppTab
{
    Today,
    Todos,
}

/// <summary>The two areas of the app: "Heute" and "TODOs".</summary>
public partial class BottomTabs
{
    [Parameter]
    public AppTab Active { get; set; }
}
