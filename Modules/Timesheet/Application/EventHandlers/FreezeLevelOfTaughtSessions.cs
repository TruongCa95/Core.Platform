using BuildingBlocks.Helpers;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;

namespace Modules.Timesheet.Application.EventHandlers
{
    /// <summary>
    /// A level change (e.g. moving to the next school year) must not re-price sessions already taught: the old level is
    /// written on every session of the class up to today that still follows the class. Later sessions keep following it.
    /// Only stages the change; the class change's unit of work saves it.
    /// </summary>
    public sealed class FreezeLevelOfTaughtSessions : INotificationHandler<ClassroomLevelChanged>
    {
        private readonly IUnitOfWork _unitOfWork;

        public FreezeLevelOfTaughtSessions(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(ClassroomLevelChanged notification, CancellationToken cancellationToken)
        {
            var endOfToday = VietnamTime.Today.AddDays(1);
            var classroomId = notification.ClassroomId;
            var pastIds = await (
                    from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                    join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                    where r.ClassRoomId == classroomId && r.Level == null && ts.Date < endOfToday
                    select r.Id)
                .ToListAsync(cancellationToken);
            if (pastIds.Count == 0) return;

            var past = await _unitOfWork.ClassRoomTimeSheets.GetListByConditionAsync(x => pastIds.Contains(x.Id));
            foreach (var link in past) link.Level = notification.OldLevel;
            await _unitOfWork.ClassRoomTimeSheets.UpdateByIdsAsync(past);
        }
    }
}
