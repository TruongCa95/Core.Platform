using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule
{
    public class GetListTimeSheetScheduleQueryHandler : IRequestHandler<GetListTimeSheetScheduleQuery, List<GetListTimeSheetScheduleQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetListTimeSheetScheduleQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<GetListTimeSheetScheduleQueryResult>> Handle(GetListTimeSheetScheduleQuery request, CancellationToken cancellationToken)
        {
            // TODO: Role check for non-full access users commented out for future implementation
            var targetTeacherId = (!request.IsFullAccess)
                ? request.CurrentUserId
                : (request.SelectedTeacherId);

            var query = _unitOfWork.TimeSheetSchedules.GetListByCondition(s => s.IsActive)
                .Join(_unitOfWork.Classrooms.GetAll(),
                      s => s.ClassroomId,
                      c => c.Id,
                      (s, c) => new { s, c });

            if (targetTeacherId.HasValue && targetTeacherId.Value != Guid.Empty)
            {
                var teacherId = targetTeacherId.Value;
                // Filter by the teacher who teaches the session, not the class's own teacher: a session
                // given to a substitute must not show under the class's teacher (and vice versa).
                query = query.Where(x => x.s.TeacherId == teacherId);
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

            var list = await query
                .OrderBy(x => x.s.ScheduledDate)
                .ThenBy(x => x.s.StartTime)
                .Select(x => new GetListTimeSheetScheduleQueryResult
                {
                    Id = x.s.Id,
                    ClassroomId = x.s.ClassroomId,
                    ClassCode = x.c.ClassCode,
                    ClassName = x.c.ClassName,
                    Level = (int)x.c.Level,
                    Location = x.c.Location,
                    TeacherId = x.s.TeacherId,
                    ScheduledDate = x.s.ScheduledDate,
                    StartTime = x.s.StartTime.ToString(@"hh\:mm"),
                    EndTime = x.s.EndTime.ToString(@"hh\:mm"),
                    RoomName = x.s.RoomName ?? x.c.Location,
                    Note = x.s.Note,
                    Status = x.s.Status,
                    IsActive = x.s.IsActive,
                    CreatedDate = x.s.CreatedDate
                })
                .ToListAsync(cancellationToken);

            return list;
        }
    }
}
