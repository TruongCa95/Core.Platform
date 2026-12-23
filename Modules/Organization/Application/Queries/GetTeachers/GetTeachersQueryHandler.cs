using BuildingBlocks.Helpers;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;

namespace Modules.Organization.Application.Queries.GetTeachers
{
    public sealed class GetTeachersQueryHandler : IRequestHandler<GetTeachersQuery, IReadOnlyList<TeacherResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITimesheetUserSource _timesheetUsers;

        public GetTeachersQueryHandler(IUnitOfWork unitOfWork, ITimesheetUserSource timesheetUsers)
        {
            _unitOfWork = unitOfWork;
            _timesheetUsers = timesheetUsers;
        }

        public async Task<IReadOnlyList<TeacherResult>> Handle(GetTeachersQuery request, CancellationToken cancellationToken)
        {
            var day = (request.OnDate ?? VietnamTime.Today).Date;
            var rows = await _unitOfWork.EmployeeAssignments.GetAll()
                .Where(a => a.IsActive && a.EffectiveFrom <= day && (a.EffectiveTo == null || a.EffectiveTo >= day))
                .Join(_unitOfWork.Positions.GetAll().Where(p => p.IsActive && p.IsTeaching), a => a.PositionId, p => p.Id, (a, p) => a)
                .Join(_unitOfWork.Employees.GetAll().Where(e => e.Status == EmployeeStatus.Active && e.UserId != null),
                    a => a.EmployeeId, e => e.Id, (a, e) => new { e.Id, UserId = e.UserId ?? Guid.Empty, e.FullName, a.OrgUnitId })
                .ToListAsync(cancellationToken);
            if (rows.Count == 0) return Array.Empty<TeacherResult>();

            var recorders = await _timesheetUsers.GetUsersWhoRecordTimesheetsAsync(cancellationToken);
            return rows.GroupBy(r => new { r.Id, r.UserId, r.FullName })
                .Select(g =>
                {
                    var centers = g.Select(r => r.OrgUnitId).Distinct().ToList();
                    return new TeacherResult(g.Key.Id, g.Key.UserId, g.Key.FullName, centers,
                        request.OrgUnitId == null || centers.Contains(request.OrgUnitId.Value), recorders.Contains(g.Key.UserId));
                })
                .OrderByDescending(t => t.InRequestedUnit).ThenBy(t => t.FullName)
                .ToList();
        }
    }
}
