using Microsoft.AspNetCore.Mvc;
using MediatR;
using VisualPlanner.Application.Items.Commands.ReparentItem;
using VisualPlanner.Application.Items.Commands.MoveItemInFlowView;
using VisualPlanner.Application.Items.Commands.DeleteItem;
using VisualPlanner.Application.Items.Queries.GetItemDeletionImpact;
using VisualPlanner.Application.Items.Commands.CreateItem;

namespace VisualPlanner.Web.Controllers.Api;

[ApiController]
[Route("api/items")]
public class ItemsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ItemsController(IMediator mediator) => _mediator = mediator;

    public record ReparentRequest(Guid? NewParentId);

    // File-Structure view tree drag (FR-005 / FR-022)
    [HttpPost("{itemId:guid}/reparent")]
    public async Task<IActionResult> Reparent(Guid itemId, [FromBody] ReparentRequest request, CancellationToken ct)
    {
        try { await _mediator.Send(new ReparentItemCommand(itemId, request.NewParentId), ct); return NoContent(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); } // cycle rejection, FR-022
    }

    public record MoveRequest(Guid ViewId, double X, double Y, Guid? DroppedOnItemId);

    // Flow-view drop (FR-025) — DroppedOnItemId null = empty-canvas = placement only
    [HttpPost("{itemId:guid}/move")]
    public async Task<IActionResult> MoveInFlowView(Guid itemId, [FromBody] MoveRequest request, CancellationToken ct)
    {
        try
        {
            await _mediator.Send(new MoveItemInFlowViewCommand(itemId, request.ViewId, request.X, request.Y, request.DroppedOnItemId), ct);
            return NoContent();
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    // FR-023 step 1 — drives the confirmation dialog's affected-count display
    [HttpGet("{itemId:guid}/deletion-impact")]
    public async Task<IActionResult> GetDeletionImpact(Guid itemId, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetItemDeletionImpactQuery(itemId), ct));

    // FR-023 step 2 — executes whichever choice the dialog returned
    [HttpDelete("{itemId:guid}")]
    public async Task<IActionResult> Delete(Guid itemId, [FromQuery] ItemDeletionStrategy strategy, CancellationToken ct)
    {
        await _mediator.Send(new DeleteItemCommand(itemId, strategy), ct);
        return NoContent();
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateItemCommand command, CancellationToken ct) =>
    Ok(await _mediator.Send(command, ct));
}