using MediatR;
using FluentValidation;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Projects;
using VisualPlanner.Domain.Aggregates.Views;

namespace VisualPlanner.Application.Projects.Commands.CreateProject;

// FR-001 (domainKey optional) + FR-010/011/012: every project gets both
// confirmed v1 views seeded immediately, so there's never a project without
// somewhere to look at it.
public record CreateProjectCommand(string Name, string? DomainKey) : IRequest<Guid>;

public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, Guid>
{
    private readonly IProjectRepository _projects;
    private readonly IViewRepository _views;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProjectCommandHandler(IProjectRepository projects, IViewRepository views, IUnitOfWork unitOfWork)
    {
        _projects = projects; _views = views; _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateProjectCommand request, CancellationToken ct)
    {
        var project = Project.Create(request.Name, request.DomainKey);
        _projects.Add(project);
        _views.Add(View.CreateFlow(project.Id));
        _views.Add(View.CreateFileStructure(project.Id));
        await _unitOfWork.SaveChangesAsync(ct);
        return project.Id;
    }
}

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
}