using Microsoft.AspNetCore.Mvc;
using MediatR;
using VisualPlanner.Application.Placements.Commands.AutoOrganizeView;
using VisualPlanner.Application.Placements.Commands.UndoAutoOrganizeView;

namespace VisualPlanner.Web.Controllers.Api;

[ApiController]
[Route("api/views/{viewId:guid}/placements")]
public class PlacementsController : ControllerBase
{
    private readonly IMediator _mediator;
    public PlacementsController(IMediator mediator) => _mediator = mediator;

    // Client holds the returned snapshot for one-click undo (FR-016) — no server-side undo stack needed.
    [HttpPost("auto-organize")]
    public async Task<IActionResult> AutoOrganize(Guid viewId, CancellationToken ct) =>
        Ok(await _mediator.Send(new AutoOrganizeViewCommand(viewId), ct));

    [HttpPost("auto-organize/undo")]
    public async Task<IActionResult> UndoAutoOrganize(Guid viewId, [FromBody] List<PlacementSnapshot> previous, CancellationToken ct)
    {
        // Concrete List<T>, not IReadOnlyList<T> — System.Text.Json's [FromBody]
        // binder needs an instantiable type; the command itself still accepts the interface.
        await _mediator.Send(new UndoAutoOrganizeViewCommand(viewId, previous), ct);
        return NoContent();
    }
}