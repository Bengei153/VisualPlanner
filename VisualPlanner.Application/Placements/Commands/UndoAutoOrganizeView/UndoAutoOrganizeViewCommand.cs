using MediatR;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Application.Placements.Commands.AutoOrganizeView;
using VisualPlanner.Domain.Aggregates.Placements;

namespace VisualPlanner.Application.Placements.Commands.UndoAutoOrganizeView;

public record UndoAutoOrganizeViewCommand(Guid ViewId, IReadOnlyList<PlacementSnapshot> PreviousPlacements) : IRequest;

public class UndoAutoOrganizeViewCommandHandler : IRequestHandler<UndoAutoOrganizeViewCommand>
{
    private readonly IPlacementRepository _placements;
    private readonly IUnitOfWork _unitOfWork;

    public UndoAutoOrganizeViewCommandHandler(IPlacementRepository placements, IUnitOfWork unitOfWork)
    {
        _placements = placements; _unitOfWork = unitOfWork;
    }

    public async Task Handle(UndoAutoOrganizeViewCommand request, CancellationToken ct)
    {
        foreach (var snapshot in request.PreviousPlacements)
        {
            var placement = await _placements.GetByViewAndItemAsync(request.ViewId, snapshot.ItemId, ct);
            placement?.MoveTo(snapshot.X, snapshot.Y);
        }
        await _unitOfWork.SaveChangesAsync(ct); // reverts as one atomic action
    }

}