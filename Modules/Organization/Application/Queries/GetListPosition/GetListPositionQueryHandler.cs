using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Organization.Application.Queries.GetListPosition
{
    public sealed class GetListPositionQueryHandler : IRequestHandler<GetListPositionQuery, IReadOnlyList<PositionResult>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetListPositionQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IReadOnlyList<PositionResult>> Handle(GetListPositionQuery request, CancellationToken cancellationToken) =>
            await _unitOfWork.Positions.GetAll()
                .Where(p => request.IncludeInactive || p.IsActive)
                .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Name)
                .Select(p => new PositionResult(p.Id, p.Code, p.Name, p.IsTeaching, p.DisplayOrder, p.IsActive))
                .ToListAsync(cancellationToken);
    }
}
