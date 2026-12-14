using Domain.Entities;
using Domain.Enums;

namespace Domain.Entities.TimeSheet
{
    /// <summary>One teacher's hand-over of a locked month to the admin, and what the admin did with it.</summary>
    public class TimesheetSubmission : BaseEntity
    {
        public Guid TeacherId { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public TimesheetSubmissionStatus Status { get; set; } = TimesheetSubmissionStatus.Submitted;

        public DateTime? SubmittedAt { get; set; }

        public DateTime? FinalizedAt { get; set; }

        /// <summary>Username of the admin who finalized (or reopened) the month.</summary>
        public string ResolvedBy { get; set; } = string.Empty;
    }
}
