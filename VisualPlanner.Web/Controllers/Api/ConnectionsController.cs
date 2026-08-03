using Microsoft.AspNetCore.Mvc;
using MediatR;
using VisualPlanner.Application.Connections.Commands.CreateConnection;

namespace VisualPlanner.Web.Controllers.Api;

[ApiController]
[Route("api/connections")]
public class ConnectionsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ConnectionsController(IMediator mediator) => _mediator = mediator;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateConnectionCommand command, CancellationToken ct) =>
        Ok(await _mediator.Send(command, ct));
}