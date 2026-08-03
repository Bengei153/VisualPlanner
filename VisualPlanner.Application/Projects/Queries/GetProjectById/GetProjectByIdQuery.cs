using MediatR;
using VisualPlanner.Application.Projects.Queries.GetAllProjects;

namespace VisualPlanner.Application.Projects.Queries.GetProjectById;

public record GetProjectByIdQuery(Guid Id) : IRequest<ProjectSummaryDto?>;

public class GetProjectByIdQueryHandler : IRequestHandler<GetProjectByIdQuery, ProjectSummaryDto?>
{
    private readonly Domain.Aggregates.Projects.IProjectRepository _projects;
    public GetProjectByIdQueryHandler(Domain.Aggregates.Projects.IProjectRepository projects) => _projects = projects;

    public async Task<ProjectSummaryDto?> Handle(GetProjectByIdQuery request, CancellationToken ct)
    {
        var project = await _projects.GetByIdAsync(request.Id, ct);
        return project is null ? null : new ProjectSummaryDto(project.Id, project.Name, project.DomainKey, project.CreatedAt);
    }
}