using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetKpiMonthInfo
{
    public class GetKpiMonthInfoQueryHandler : IRequestHandler<GetKpiMonthInfoQuery, KpiMonthInfoDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;
        private readonly IClassroomQueries _classrooms;

        public GetKpiMonthInfoQueryHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
            _classrooms = classrooms;
        }

        public async Task<KpiMonthInfoDTO> Handle(GetKpiMonthInfoQuery request, CancellationToken cancellationToken)
        {
            var info = await KpiChangeRules.GetMonthInfoAsync(request.Year, request.Month, _timesheets, _unitOfWork, cancellationToken);
            if (request.Scope.IsAll) return info;

            // Only the classes of the caller's units: who taught the others is not theirs to see.
            var inScope = (await _classrooms.GetIdsInUnitsAsync(request.Scope.Units.ToList(), cancellationToken)).ToHashSet();
            info.TeachersByClassroom = info.TeachersByClassroom.Where(p => inScope.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
            info.LockedClassroomIds = info.LockedClassroomIds.Where(inScope.Contains).ToList();
            return info;
        }
    }
}
