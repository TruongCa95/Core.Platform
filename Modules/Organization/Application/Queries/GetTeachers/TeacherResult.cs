namespace Modules.Organization.Application.Queries.GetTeachers
{
    /// <param name="UserId">The login (what classes and schedules store as teacher id).</param>
    /// <param name="OrgUnitIds">The units where they hold a teaching assignment on the day.</param>
    /// <param name="InRequestedUnit">They teach at the requested unit; false marks a teacher of another unit (D1-6).</param>
    /// <param name="CanRecordTimesheets">
    /// Their roles let them record and submit timesheets. False is a warning only: they can be scheduled, but could not
    /// confirm their sessions until an administrator gives them a role.
    /// </param>
    public sealed record TeacherResult(Guid EmployeeId, Guid UserId, string FullName, IReadOnlyList<Guid> OrgUnitIds,
        bool InRequestedUnit, bool CanRecordTimesheets);
}
