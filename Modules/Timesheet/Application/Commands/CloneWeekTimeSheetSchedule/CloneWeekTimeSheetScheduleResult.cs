using MediatR;

namespace Modules.Timesheet.Application.Commands.CloneWeekTimeSheetSchedule
{
    public class CloneWeekTimeSheetScheduleResult
    {
        public DateTime SourceWeekStart { get; set; }
        public DateTime SourceWeekEnd { get; set; }
        public DateTime TargetWeekStart { get; set; }
        public DateTime TargetWeekEnd { get; set; }
        public int ClonedCount { get; set; }
        public int SkippedCount { get; set; }
        public List<Guid> CreatedScheduleIds { get; set; } = new();
        public string Message { get; set; } = string.Empty;
    }
}
