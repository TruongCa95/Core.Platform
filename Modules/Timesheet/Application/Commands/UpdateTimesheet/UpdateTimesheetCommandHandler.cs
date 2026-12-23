using BuildingBlocks.Identity;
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

        private readonly ICurrentUserService _currentUser;

        public UpdateTimesheetCommandHandler(IUnitOfWork unitOfWork, ITimesheetLockGuard lockGuard, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _lockGuard = lockGuard;
            _currentUser = currentUser;
        }
        public async Task<bool> Handle(UpdateTimesheetCommand request, CancellationToken cancellationToken)
        {
            var timesheet = await _unitOfWork.TimeSheets.GetListByCondition(x => x.IsActive && x.Id == request.Id).FirstOrDefaultAsync(cancellationToken);
            if (timesheet == null)
            {
                return false;
            }

            // The sessions as they are now and as they will be: the caller must own both, and both months (for
            // their owners) must be open. So nobody moves a session into or out of someone else's hands or a closed month.
            var current = await _unitOfWork.ClassRoomTimeSheets.GetListByConditionAsync(x => x.TimeSheetId == request.Id);
            var before = current.Any()
                ? current.Select(l => new TimesheetSessionRef(timesheet.Date, l.ClassRoomId ?? Guid.Empty, l.TeacherId)).ToList()
                : new List<TimesheetSessionRef> { new(timesheet.Date, Guid.Empty, null) };
            var after = request.Classrooms != null && request.Classrooms.Any()
                ? request.Classrooms.Select(c => new TimesheetSessionRef(request.Date, c.ClassroomId, c.TeacherId == Guid.Empty ? null : c.TeacherId)).ToList()
                : before.Select(s => s with { Date = request.Date }).ToList();
            await _lockGuard.EnsureCanChangeAsync(before.Concat(after).ToList(), cancellationToken, request.Scope);

            timesheet.UpdatedDate = DateTime.UtcNow;
            timesheet.Description = request.Description;
            timesheet.Date = request.Date;
            timesheet.Name = TimeHelper.GenerateTimesheetName(request.Date);
            var user = await _currentUser.GetAsync(cancellationToken);
            SessionCompletion.Apply(timesheet, request.IsCompleted, user.Username);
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
