using MediatR;

namespace Modules.Timesheet.Application.Commands.DeleteTimeSheetSchedule
{
    public class DeleteTimeSheetScheduleCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }
}
