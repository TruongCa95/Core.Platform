using BuildingBlocks.Helpers;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Queries.GetListRevenueEntry
{
    public class GetListRevenueEntryQueryHandler : IRequestHandler<GetListRevenueEntryQuery, List<RevenueEntryDTO>>
    {
        private readonly IUnitOfWork _unitOfWork;

        private readonly IClassroomQueries _classrooms;

        public GetListRevenueEntryQueryHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _classrooms = classrooms;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<RevenueEntryDTO>> Handle(GetListRevenueEntryQuery request, CancellationToken cancellationToken)
        {
            var entries = await _unitOfWork.RevenueEntries.GetAll()
                .Where(e => e.IsActive && e.Year == request.Year && (request.Month == null || e.Month == request.Month))
                .ToListAsync(cancellationToken);
            var classIds = entries.Where(e => e.ClassroomId.HasValue).Select(e => e.ClassroomId!.Value).Distinct().ToList();
            var classes = classIds.Count == 0
                ? new Dictionary<Guid, (string Code, string Name)>()
                : (await _classrooms.GetByIdsAsync(classIds, cancellationToken))
                    .ToDictionary(c => c.Id, c => (Code: c.ClassCode, Name: c.ClassName));

            return entries
                .OrderBy(e => e.Month).ThenBy(e => e.ClassroomId.HasValue && classes.ContainsKey(e.ClassroomId.Value) ? classes[e.ClassroomId.Value].Code : "~")
                .Select(e =>
                {
                    var cls = e.ClassroomId is { } id && classes.TryGetValue(id, out var c) ? c : (Code: string.Empty, Name: string.Empty);
                    return new RevenueEntryDTO(e.Id, e.Year, e.Month, e.ClassroomId, cls.Code, cls.Name, e.Amount, e.Note, e.UpdatedBy, e.UpdatedDate.AsUtc());
                })
                .ToList();
        }
    }
}
