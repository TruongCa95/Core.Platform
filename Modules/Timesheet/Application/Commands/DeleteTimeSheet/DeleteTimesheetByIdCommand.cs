using MediatR;

namespace Modules.Timesheet.Application.Commands.DeleteTimesheet
{
    public class DeleteTimesheetByIdCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }
}
