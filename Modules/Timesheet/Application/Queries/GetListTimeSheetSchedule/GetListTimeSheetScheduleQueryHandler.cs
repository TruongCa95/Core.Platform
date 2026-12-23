using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule
{
    public class GetListTimeSheetScheduleQueryHandler : IRequestHandler<GetListTimeSheetScheduleQuery, List<GetListTimeSheetScheduleQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;

        public GetListTimeSheetScheduleQueryHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
        }

        public async Task<List<GetListTimeSheetScheduleQueryResult>> Handle(GetListTimeSheetScheduleQuery request, CancellationToken cancellationToken)
        {
            // TODO: Role check for non-full access users commented out for future implementation
            var targetTeacherId = (!request.IsFullAccess)
                ? request.CurrentUserId
                : (request.SelectedTeacherId);

            var query = _unitOfWork.TimeSheetSchedules.GetAll().Where(s => s.IsActive).Select(s => new { s });

            if (targetTeacherId.HasValue && targetTeacherId.Value != Guid.Empty)
            {
                var teacherId = targetTeacherId.Value;
                // Filter by the teacher who teaches the session, not the class's own teacher: a session
                // given to a substitute must not show under the class's teacher (and vice versa).
                query = query.Where(x => x.s.TeacherId == teacherId);
            }

            if (!request.Scope.IsAll)
            {
                var unitClassIds = await _classrooms.GetIdsInUnitsAsync(request.Scope.Units.ToList(), cancellationToken);
                query = query.Where(x => unitClassIds.Contains(x.s.ClassroomId));
            }

            if (request.ClassroomId.HasValue && request.ClassroomId.Value != Guid.Empty)
            {
                query = query.Where(x => x.s.ClassroomId == request.ClassroomId.Value);
            }

            if (request.FromDate.HasValue)
            {
                query = query.Where(x => x.s.ScheduledDate >= request.FromDate.Value.Date);
            }

            if (request.ToDate.HasValue)
            {
                query = query.Where(x => x.s.ScheduledDate <= request.ToDate.Value.Date);
            }

            var schedules = await query
                .OrderBy(x => x.s.ScheduledDate)
                .ThenBy(x => x.s.StartTime)
                .Select(x => x.s)
                .ToListAsync(cancellationToken);

            // Class details come from the Classroom module; a schedule of an unknown class is not listed.
            var classes = (await _classrooms.GetByIdsAsync(schedules.Select(s => s.ClassroomId).Distinct().ToList(), cancellationToken))
                .ToDictionary(c => c.Id);

            return schedules
                .Where(s => classes.ContainsKey(s.ClassroomId))
                .Select(s =>
                {
                    var c = classes[s.ClassroomId];
                    return new GetListTimeSheetScheduleQueryResult
                    {
                        Id = s.Id,
                        ClassroomId = s.ClassroomId,
                        ClassCode = c.ClassCode,
                        ClassName = c.ClassName,
                        Level = (int)c.Level,
                        Location = c.Location,
                        TeacherId = s.TeacherId,
                        ScheduledDate = s.ScheduledDate,
                        StartTime = s.StartTime.ToString(@"hh\:mm"),
                        EndTime = s.EndTime.ToString(@"hh\:mm"),
                        RoomName = s.RoomName ?? c.Location,
                        Note = s.Note,
                        Status = s.Status,
                        IsActive = s.IsActive,
                        CreatedDate = s.CreatedDate
                    };
                })
                .ToList();
        }
    }
}
