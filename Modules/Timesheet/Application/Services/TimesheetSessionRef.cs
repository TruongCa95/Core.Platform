namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// One session a change touches: its date, its class, and the substitute who taught it (null: the class's own
    /// teacher). A timesheet without any class link is passed with <see cref="Guid.Empty"/> as its class: it has no
    /// owner, so only someone who may change everyone's timesheets can change it.
    /// </summary>
    public sealed record TimesheetSessionRef(DateTime Date, Guid ClassroomId, Guid? SubstituteTeacherId);
}
