using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;

namespace Schrittweise.Web.Pages;

/// <summary>All routines, those for today first.</summary>
public partial class Routines
{
    private RoutineList? _list;

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    protected override async Task OnInitializedAsync() => _list = await Mediator.Send(new GetAllRoutinesQuery());
}
