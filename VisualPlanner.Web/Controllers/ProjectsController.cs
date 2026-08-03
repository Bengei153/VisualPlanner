using Microsoft.AspNetCore.Mvc;
using MediatR;
using VisualPlanner.Application.Projects.Commands.CreateProject;
using VisualPlanner.Application.Projects.Queries.GetAllProjects;
using VisualPlanner.Application.Projects.Queries.GetProjectById;

namespace VisualPlanner.Web.Controllers;

public class ProjectsController : Controller
{
    private readonly IMediator _mediator;
    public ProjectsController(IMediator mediator) => _mediator = mediator;

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _mediator.Send(new GetAllProjectsQuery(), ct));

    [HttpGet]
    public IActionResult Create() => View(new CreateProjectCommand("", null));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProjectCommand command, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(command);
        var projectId = await _mediator.Send(command, ct);
        return RedirectToAction(nameof(Canvas), new { id = projectId });
    }

    // Shell page — the JS canvas client (Flow/File-Structure tabs, drag/drop)
    // mounts here and drives everything else through the JSON endpoints below.
    public async Task<IActionResult> Canvas(Guid id, CancellationToken ct)
    {
        var project = await _mediator.Send(new GetProjectByIdQuery(id), ct);
        return project is null ? NotFound() : View(project);
    }
}