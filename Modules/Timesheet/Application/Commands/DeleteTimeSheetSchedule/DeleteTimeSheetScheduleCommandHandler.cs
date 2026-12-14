using Domain.Repositories;
using MediatR;
using System.Linq;

namespace Modules.Timesheet.Application.Commands.DeleteTimeSheetSchedule
{
    public class DeleteTimeSheetScheduleCommandHandler : IRequestHandler<DeleteTimeSheetScheduleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteTimeSheetScheduleCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(DeleteTimeSheetScheduleCommand request, CancellationToken cancellationToken)
        {
            var schedule = await _unitOfWork.TimeSheetSchedules.GetByIdAsync(request.Id);
            if (schedule == null) return false;

            schedule.IsActive = false;

            // Delete corresponding timesheet
            var classRoomTimeSheets = await _unitOfWork.ClassRoomTimeSheets
                .GetListByConditionAsync(x => x.ClassRoomId == schedule.ClassroomId);
            
            var timeSheetIds = classRoomTimeSheets
                .Where(x => x.TimeSheetId.HasValue)
                .Select(x => x.TimeSheetId.Value)
                .ToList();

            if (timeSheetIds.Any())
            {
                var targetTimeSheets = await _unitOfWork.TimeSheets
                    .GetListByConditionAsync(x => x.Date.Date == schedule.ScheduledDate.Date);

                var targetTimeSheet = targetTimeSheets.FirstOrDefault(x => timeSheetIds.Contains(x.Id));

                if (targetTimeSheet != null)
                {
                    var relationships = await _unitOfWork.ClassRoomTimeSheets
                        .GetListByConditionAsync(x => x.TimeSheetId == targetTimeSheet.Id);
                    if (relationships.Any())
                    {
                        await _unitOfWork.ClassRoomTimeSheets.DeleteByIdsAsync(relationships.Select(x => x.Id));
                    }

                    var reviews = await _unitOfWork.TimesheetReviews
                        .GetListByConditionAsync(x => x.TimesheetId == targetTimeSheet.Id);
                    if (reviews.Any())
                    {
                        await _unitOfWork.TimesheetReviews.DeleteByIdsAsync(reviews.Select(x => x.Id));
                    }

                    await _unitOfWork.TimeSheets.DeleteAsync(targetTimeSheet.Id);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
