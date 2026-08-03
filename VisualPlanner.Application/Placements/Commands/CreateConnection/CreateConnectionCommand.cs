using MediatR;
using FluentValidation;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Application.Connections.Commands.CreateConnection;

// FR-006 / FR-008 / FR-009 — no parent/nesting check, by design.
public record CreateConnectionCommand(
    Guid ProjectId, Guid SourceItemId, Guid TargetItemId, ConnectionDirection Direction, string? Label) : IRequest<Guid>;

public class CreateConnectionCommandHandler : IRequestHandler<CreateConnectionCommand, Guid>
{
    private readonly IConnectionRepository _connections;
    private readonly IUnitOfWork _unitOfWork;

    public CreateConnectionCommandHandler(IConnectionRepository connections, IUnitOfWork unitOfWork)
    {
        _connections = connections; _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateConnectionCommand request, CancellationToken ct)
    {
        var connection = Connection.Create(request.ProjectId, request.SourceItemId, request.TargetItemId, request.Direction, request.Label);
        _connections.Add(connection);
        await _unitOfWork.SaveChangesAsync(ct);
        return connection.Id;
    }
}

public class CreateConnectionCommandValidator : AbstractValidator<CreateConnectionCommand>
{
    public CreateConnectionCommandValidator()
    {
        RuleFor(x => x.SourceItemId).NotEmpty();
        RuleFor(x => x.TargetItemId).NotEmpty();
        RuleFor(x => x).Must(x => x.SourceItemId != x.TargetItemId).WithMessage("An item cannot connect to itself.");
    }
}