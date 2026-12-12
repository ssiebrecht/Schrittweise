using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;

namespace Schrittweise.Web.Pages;

/// <summary>Start empty or from a template.</summary>
public partial class NewRoutine
{
    private IReadOnlyList<RoutineTemplateItem> _templates = [];

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    protected override async Task OnInitializedAsync() => _templates = await Mediator.Send(new GetRoutineTemplatesQuery());
}
