namespace Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule
{
    public class GetListTimeSheetScheduleQueryResult
    {
        public Guid Id { get; set; }
        public Guid ClassroomId { get; set; }
        public string ClassCode { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public int Level { get; set; }
        public string Location { get; set; } = string.Empty;
        public Guid TeacherId { get; set; }
        public DateTime ScheduledDate { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string? RoomName { get; set; }
        public string? Note { get; set; }
        public int Status { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
