using BuildingBlocks.Helpers;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListKpiChangeRequest
{
    public class GetListKpiChangeRequestQueryHandler : IRequestHandler<GetListKpiChangeRequestQuery, List<KpiChangeRequestDTO>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;

        public GetListKpiChangeRequestQueryHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
        }

        public async Task<List<KpiChangeRequestDTO>> Handle(GetListKpiChangeRequestQuery request, CancellationToken cancellationToken)
        {
            var query = _unitOfWork.KpiChangeRequests.GetAll()
                .Where(r => r.IsActive && r.Year == request.Year && r.Month == request.Month);
            if (!request.Scope.IsAll)
            {
                var unitClassIds = await _classrooms.GetIdsInUnitsAsync(request.Scope.Units.ToList(), cancellationToken);
                query = query.Where(r => unitClassIds.Contains(r.ClassroomId));
            }
            if (request.Status is { } status) query = query.Where(r => r.Status == status);
            var rows = await query.OrderByDescending(r => r.RequestedAt).ToListAsync(cancellationToken);

            var classes = (await _classrooms.GetByIdsAsync(rows.Select(r => r.ClassroomId).Distinct().ToList(), cancellationToken))
                .ToDictionary(c => c.Id);
            return rows.Select(r =>
            {
                classes.TryGetValue(r.ClassroomId, out var cls);
                return new KpiChangeRequestDTO
                {
                    Id = r.Id,
                    ClassroomId = r.ClassroomId,
                    ClassCode = cls?.ClassCode ?? string.Empty,
                    ClassName = cls?.ClassName ?? string.Empty,
                    TeacherId = cls?.TeacherId,
                    Year = r.Year,
                    Month = r.Month,
                    CurrentKPI = r.CurrentKPI,
                    RequestedKPI = r.RequestedKPI,
                    Note = r.Note,
                    Reason = r.Reason,
                    Status = r.Status,
                    RequestedById = r.RequestedById,
                    RequestedBy = r.RequestedBy,
                    RequestedAt = r.RequestedAt.AsUtc(),
                    ReviewedBy = r.ReviewedBy,
                    ReviewedAt = r.ReviewedAt.AsUtc(),
                    ReviewNote = r.ReviewNote,
                };
            }).ToList();
        }
    }
}
