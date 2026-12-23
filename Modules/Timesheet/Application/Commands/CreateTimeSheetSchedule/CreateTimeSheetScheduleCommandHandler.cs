using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Helpers;
using System.Linq;

namespace Modules.Timesheet.Application.Commands.CreateTimeSheetSchedule
{
    public class CreateTimeSheetScheduleCommandHandler : IRequestHandler<CreateTimeSheetScheduleCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IClassUnitScope _unitScope;

        public CreateTimeSheetScheduleCommandHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms, IClassUnitScope unitScope)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _unitScope = unitScope;
        }

        public async Task<Guid> Handle(CreateTimeSheetScheduleCommand request, CancellationToken cancellationToken)
        {
            await _unitScope.EnsureInScopeAsync(request.Scope, new[] { request.ClassroomId }, cancellationToken);

            TimeSpan start = TimeSpan.TryParse(request.StartTime, out var parsedStart) ? parsedStart : new TimeSpan(18, 0, 0);
            TimeSpan end = TimeSpan.TryParse(request.EndTime, out var parsedEnd) ? parsedEnd : new TimeSpan(19, 30, 0);

            var entity = new TimeSheetSchedule
            {
                Id = Guid.NewGuid(),
                ClassroomId = request.ClassroomId,
                TeacherId = request.TeacherId,
                ScheduledDate = request.ScheduledDate.Date,
                StartTime = start,
                EndTime = end,
                RoomName = request.RoomName,
                Note = request.Note,
                Status = 0,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            };

            await _unitOfWork.TimeSheetSchedules.AddAsync(entity);

            await TimeSheetScheduleHelper.CreateAutoTimeSheetAsync(_unitOfWork, _classrooms, request.ClassroomId, request.ScheduledDate, request.TeacherId);

            await _unitOfWork.CompleteAsync();

            return entity.Id;
        }
    }
}
