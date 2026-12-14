using MediatR;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Commands.UpdateTimesheet
{
    public class UpdateTimesheetCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public string Description { get; set; } = string.Empty;

        public DateTime Date {  get; set; }

        public List<ClassroomDTO> Classrooms { get; set; } = new List<ClassroomDTO>();

        public List<TimesheetReviewDTO> TimesheetReviews { get; set; } = new List<TimesheetReviewDTO>();
    }
}
