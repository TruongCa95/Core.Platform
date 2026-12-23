using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Audit.Application.Queries.GetAuditModules
{
    public sealed class GetAuditModulesQueryHandler : IRequestHandler<GetAuditModulesQuery, IReadOnlyList<string>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetAuditModulesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IReadOnlyList<string>> Handle(GetAuditModulesQuery request, CancellationToken cancellationToken)
        {
            if (request.Scope.IsNone) return Array.Empty<string>();
            var query = _unitOfWork.AuditEntries.GetAll();
            if (!request.Scope.IsAll)
            {
                var units = request.Scope.Units.ToList();
                query = query.Where(l => l.OrgUnitId != null && units.Contains(l.OrgUnitId.Value));
            }
            return await query.Select(l => l.Module).Distinct().OrderBy(m => m).ToListAsync(cancellationToken);
        }
    }
}
