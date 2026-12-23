using Domain.Repositories;
using MediatR;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Application.Commands.DeleteTimesheet
{
    public class DeleteTimesheetByIdCommandHandler : IRequestHandler<DeleteTimesheetByIdCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        private readonly ITimesheetLockGuard _lockGuard;

        public DeleteTimesheetByIdCommandHandler(IUnitOfWork unitOfWork, ITimesheetLockGuard lockGuard)
        {
            _unitOfWork = unitOfWork;
            _lockGuard = lockGuard;
        }

        public async Task<bool> Handle(DeleteTimesheetByIdCommand request, CancellationToken cancellationToken)
        {
            var timesheet = await _unitOfWork.TimeSheets.GetOne(x => x.Id == request.Id);
            if (timesheet == null)
            {
                return false;
            }

            // Hard-delete the record and its related rows so nothing is left dangling.
            var relationships = await _unitOfWork.ClassRoomTimeSheets
                .GetListByConditionAsync(x => x.TimeSheetId == request.Id);

            // Only the owner of every session (or someone who may change everyone's), in a month still open for the owner.
            await _lockGuard.EnsureCanChangeAsync(relationships.Any()
                ? relationships.Select(l => new TimesheetSessionRef(timesheet.Date, l.ClassRoomId ?? Guid.Empty, l.TeacherId)).ToList()
                : new[] { new TimesheetSessionRef(timesheet.Date, Guid.Empty, null) }, cancellationToken, request.Scope);
            if (relationships.Any())
            {
                await _unitOfWork.ClassRoomTimeSheets.DeleteByIdsAsync(relationships.Select(x => x.Id));
            }

            var reviews = await _unitOfWork.TimesheetReviews
                .GetListByConditionAsync(x => x.TimesheetId == request.Id);
            if (reviews.Any())
            {
                await _unitOfWork.TimesheetReviews.DeleteByIdsAsync(reviews.Select(x => x.Id));
            }

            await _unitOfWork.TimeSheets.DeleteAsync(timesheet.Id);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
