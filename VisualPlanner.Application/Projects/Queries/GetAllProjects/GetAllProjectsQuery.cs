using MediatR;
using VisualPlanner.Domain.Aggregates.Projects;

namespace VisualPlanner.Application.Projects.Queries.GetAllProjects;

// Project is a deliberately thin aggregate (no child collections) — going
// through the repository here costs nothing extra over a raw DbContext
// projection, unlike Item, so the read/write split from the Infrastructure
// turn doesn't apply the same way for this one.
public record GetAllProjectsQuery : IRequest<IReadOnlyList<ProjectSummaryDto>>;
public record ProjectSummaryDto(Guid Id, string Name, string? DomainKey, DateTimeOffset CreatedAt);

public class GetAllProjectsQueryHandler : IRequestHandler<GetAllProjectsQuery, IReadOnlyList<ProjectSummaryDto>>
{
    private readonly IProjectRepository _projects;
    public GetAllProjectsQueryHandler(IProjectRepository projects) => _projects = projects;

    public async Task<IReadOnlyList<ProjectSummaryDto>> Handle(GetAllProjectsQuery request, CancellationToken ct) =>
        (await _projects.GetAllAsync(ct)).Select(p => new ProjectSummaryDto(p.Id, p.Name, p.DomainKey, p.CreatedAt)).ToList();
}