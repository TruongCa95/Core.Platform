using MediatR;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Commands.UpdateTimesheet
{
    public class UpdateTimesheetCommand : IRequest<bool>, BuildingBlocks.Identity.IReferencesUsers
    {
        public Guid Id { get; set; }

        public string Description { get; set; } = string.Empty;

        public DateTime Date {  get; set; }

        public List<ClassroomDTO> Classrooms { get; set; } = new List<ClassroomDTO>();

        public List<TimesheetReviewDTO> TimesheetReviews { get; set; } = new List<TimesheetReviewDTO>();

        /// <summary>The teacher confirms the session as taught ("đã dạy xong"), or takes the mark back; allowed from the session's day on.</summary>
        public bool IsCompleted { get; set; }

        public IEnumerable<Guid?> ReferencedUserIds() => Classrooms.Select(c => c.TeacherId);
    }
}
