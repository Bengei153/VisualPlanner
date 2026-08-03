using Microsoft.AspNetCore.Mvc;
using MediatR;
using VisualPlanner.Application.Views.Queries.GetFlowViewData;

namespace VisualPlanner.Web.Controllers.Api;

[ApiController]
[Route("api/projects/{projectId:guid}/flow-view")]
public class ViewsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ViewsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetFlowViewData(Guid projectId, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetFlowViewDataQuery(projectId), ct));
}