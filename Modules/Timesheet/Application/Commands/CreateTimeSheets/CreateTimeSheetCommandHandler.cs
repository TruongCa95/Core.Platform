using BuildingBlocks.Identity;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using Modules.Timesheet.Application.Helpers;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Application.Commands.CreateTimeSheets
{
    public class CreateTimeSheetCommandHandler : IRequestHandler<CreateTimesheetCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CreateTimeSheetCommandHandler> _logger;
        private readonly ITimesheetLockGuard _lockGuard;
        private readonly ICurrentUserService _currentUser;
        public CreateTimeSheetCommandHandler(IUnitOfWork unitOfWork, ILogger<CreateTimeSheetCommandHandler> logger, ITimesheetLockGuard lockGuard, ICurrentUserService currentUser)
        {
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _lockGuard = lockGuard;
        }

        public async Task<Guid> Handle(CreateTimesheetCommand request, CancellationToken cancellationToken)
        {
            // Outside the try below so a locked month reaches the caller as a 403 instead of being logged and swallowed.
            await _lockGuard.EnsureCanChangeAsync(Sessions(request), cancellationToken, request.Scope);

            try
            {
                var timesheet = new TimeSheet
                {
                    Id = Guid.NewGuid(),
                    Name = TimeHelper.GenerateTimesheetName(request.Date),
                    Date = request.Date,
                    Description = request.Description,
                };
                if (request.IsCompleted)
                {
                    var user = await _currentUser.GetAsync(cancellationToken);
                    SessionCompletion.Apply(timesheet, true, user.Username);
                }
                var relationships = request.Classrooms.Select(classroom => new ClassRoomTimeSheet
                {
                    TimeSheetId = timesheet.Id,
                    ClassRoomId = classroom.ClassroomId,
                    NumberOfStudent = classroom.NumberOfStudent,
                    TeacherId = classroom.TeacherId == Guid.Empty ? null : classroom.TeacherId,
                });

                var timesheetReview = request.TimesheetReviews.Select(review => new TimesheetReview
                {
                    Progress = review.Progress,
                    Review = review.Review,
                    StudentId = review.StudentId,
                    TimesheetId = timesheet.Id,
                });

                await _unitOfWork.TimeSheets.AddAsync(timesheet);
                await _unitOfWork.ClassRoomTimeSheets.AddRangeAsync(relationships);
                await _unitOfWork.TimesheetReviews.AddRangeAsync(timesheetReview);
                await _unitOfWork.CompleteAsync();
                return timesheet.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating timesheet");
                throw;
            }
        }

        /// <summary>The sessions being created; a timesheet without classes still has a date (and no owner).</summary>
        private static IReadOnlyCollection<TimesheetSessionRef> Sessions(CreateTimesheetCommand request) =>
            request.Classrooms.Count == 0
                ? new[] { new TimesheetSessionRef(request.Date, Guid.Empty, null) }
                : request.Classrooms.Select(c => new TimesheetSessionRef(request.Date, c.ClassroomId, c.TeacherId)).ToList();
    }
}
