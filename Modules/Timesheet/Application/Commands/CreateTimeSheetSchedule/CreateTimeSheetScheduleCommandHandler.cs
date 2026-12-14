using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Timesheet.Application.Helpers;
using System.Linq;

namespace Modules.Timesheet.Application.Commands.CreateTimeSheetSchedule
{
    public class CreateTimeSheetScheduleCommandHandler : IRequestHandler<CreateTimeSheetScheduleCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateTimeSheetScheduleCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateTimeSheetScheduleCommand request, CancellationToken cancellationToken)
        {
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
                CreatedDate = DateTime.Now
            };

            await _unitOfWork.TimeSheetSchedules.AddAsync(entity);

            await TimeSheetScheduleHelper.CreateAutoTimeSheetAsync(_unitOfWork, request.ClassroomId, request.ScheduledDate, request.TeacherId);

            await _unitOfWork.CompleteAsync();

            return entity.Id;
        }
    }
}
