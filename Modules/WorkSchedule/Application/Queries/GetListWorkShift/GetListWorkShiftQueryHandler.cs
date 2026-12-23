using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Queries.GetListWorkShift
{
    public sealed class GetListWorkShiftQueryHandler : IRequestHandler<GetListWorkShiftQuery, List<WorkShiftResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkScheduleCalculator _calculator;

        public GetListWorkShiftQueryHandler(IUnitOfWork unitOfWork, IWorkScheduleCalculator calculator)
        {
            _unitOfWork = unitOfWork;
            _calculator = calculator;
        }

        public async Task<List<WorkShiftResult>> Handle(GetListWorkShiftQuery request, CancellationToken cancellationToken)
        {
            if (request.Scope.IsNone) return new List<WorkShiftResult>();
            var query = _unitOfWork.WorkShifts.GetAll();
            if (!request.Scope.IsAll)
            {
                var units = request.Scope.Units.ToList();
                query = query.Where(s => s.OrgUnitId == null || units.Contains(s.OrgUnitId.Value));
            }
            if (!request.IncludeInactive) query = query.Where(s => s.IsActive);

            var shifts = await query.OrderBy(s => s.StartTime).ThenBy(s => s.Name).ToListAsync(cancellationToken);
            if (request.OnDate is { } day) shifts = shifts.Where(s => s.IsUsableOn(day)).ToList();

            return shifts.Select(s =>
            {
                var minutes = PlannedMinutes(s.StartTime, s.EndTime, s.BreakMinutes, s.TimeZoneId, day: request.OnDate ?? DateTime.UtcNow.Date);
                return new WorkShiftResult(s.Id, s.Code, s.Name, WorkClock.Text(s.StartTime), WorkClock.Text(s.EndTime), s.BreakMinutes, s.TimeZoneId,
                    s.OrgUnitId, s.ValidFrom, s.ValidTo, s.IsActive, s.EndTime <= s.StartTime, minutes);
            }).ToList();
        }

        /// <summary>Paid minutes on a sample day; 0 if the stored zone is no longer known to this server.</summary>
        private int PlannedMinutes(TimeSpan start, TimeSpan end, int breakMinutes, string zone, DateTime day)
        {
            try { return _calculator.Resolve(day, start, end, breakMinutes, zone).PlannedMinutes; }
            catch (ArgumentException) { return 0; }
        }
    }
}
