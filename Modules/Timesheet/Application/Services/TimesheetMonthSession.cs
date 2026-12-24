namespace Modules.Timesheet.Application.Services
{
    /// <summary>One session a teacher owns in a month (the teacher is the recorded substitute, else the class's own teacher).</summary>
    public sealed record TimesheetMonthSession(Guid LinkId, Guid TimeSheetId, Guid ClassroomId, bool Confirmed, DateTime LinkUpdated, DateTime SessionUpdated, DateTime? CompletedAt);
}
