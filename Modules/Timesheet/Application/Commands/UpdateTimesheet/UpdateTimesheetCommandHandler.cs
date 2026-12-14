using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Application.Helpers;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Application.Commands.UpdateTimesheet
{
    public class UpdateTimesheetCommandHandler : IRequestHandler<UpdateTimesheetCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        private readonly ITimesheetLockGuard _lockGuard;

        public UpdateTimesheetCommandHandler(IUnitOfWork unitOfWork, ITimesheetLockGuard lockGuard) { _unitOfWork = unitOfWork; _lockGuard = lockGuard; }
        public async Task<bool> Handle(UpdateTimesheetCommand request, CancellationToken cancellationToken)
        {
            var timesheet = await _unitOfWork.TimeSheets.GetListByCondition(x => x.IsActive && x.Id == request.Id).FirstOrDefaultAsync(cancellationToken);
            if (timesheet == null)
            {
                return false;
            }

            // Both the month the record is in now and the month it is being moved to must be editable.
            await _lockGuard.EnsureCanEditAsync(new[] { timesheet.Date, request.Date }, cancellationToken);

            timesheet.UpdatedDate = DateTime.UtcNow;
            timesheet.Description = request.Description;
            timesheet.Date = request.Date;
            timesheet.Name = TimeHelper.GenerateTimesheetName(request.Date);
            await _unitOfWork.TimeSheets.UpdateAsync(timesheet);

            // Replace the classroom links when the caller supplies them so the edit form
            // can change the classroom and/or number of students on a record.
            if (request.Classrooms != null && request.Classrooms.Any())
            {
                var existingRelationships = await _unitOfWork.ClassRoomTimeSheets
                    .GetListByConditionAsync(x => x.TimeSheetId == request.Id);
                if (existingRelationships.Any())
                {
                    await _unitOfWork.ClassRoomTimeSheets.DeleteByIdsAsync(existingRelationships.Select(x => x.Id));
                }

                var relationships = request.Classrooms.Select(classroom => new ClassRoomTimeSheet
                {
                    TimeSheetId = timesheet.Id,
                    ClassRoomId = classroom.ClassroomId,
                    NumberOfStudent = classroom.NumberOfStudent,
                    TeacherId = classroom.TeacherId == Guid.Empty ? null : classroom.TeacherId,
                });
                await _unitOfWork.ClassRoomTimeSheets.AddRangeAsync(relationships);
            }

            // Replace the reviews with the set from the form (allows adding, editing and removing).
            var existingReviews = await _unitOfWork.TimesheetReviews
                .GetListByConditionAsync(x => x.TimesheetId == request.Id);
            if (existingReviews.Any())
            {
                await _unitOfWork.TimesheetReviews.DeleteByIdsAsync(existingReviews.Select(x => x.Id));
            }

            if (request.TimesheetReviews != null && request.TimesheetReviews.Any())
            {
                var reviews = request.TimesheetReviews.Select(review => new TimesheetReview
                {
                    Progress = review.Progress,
                    Review = review.Review,
                    StudentId = review.StudentId,
                    TimesheetId = timesheet.Id,
                });
                await _unitOfWork.TimesheetReviews.AddRangeAsync(reviews);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
