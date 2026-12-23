namespace Modules.WorkSchedule.Contracts
{
    /// <summary>A scheduled teaching session of one teacher, as the work schedule needs it to warn about overlaps.</summary>
    /// <param name="Id">The teaching schedule row (what a reviewed warning refers to).</param>
    /// <param name="TeacherUserId">The teacher's login id (the timesheet module's teacher id).</param>
    /// <param name="Date">The day, in Vietnam time.</param>
    public sealed record TeachingSession(Guid Id, Guid TeacherUserId, DateTime Date, TimeSpan StartTime, TimeSpan EndTime, Guid ClassroomId, string ClassName);
}
