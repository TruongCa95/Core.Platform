using System.ComponentModel.DataAnnotations.Schema;
using Domain.Entities;

namespace Domain.Entities.TimeSheet
{
    [Table("timesheetschedules")]
    public class TimeSheetSchedule : BaseEntity
    {
        public Guid ClassroomId { get; set; }

        public Guid TeacherId { get; set; }

        public DateTime ScheduledDate { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public string? RoomName { get; set; }

        public string? Note { get; set; }

        public int Status { get; set; } = 0;
    }
}
