namespace Modules.Organization.Application.Services
{
    /// <summary>Action codes this module writes to the audit trail (machine-readable; the wording is in the messages class).</summary>
    public static class AuditActions
    {
        public const string PositionCreated = "PositionCreated";
        public const string PositionUpdated = "PositionUpdated";
        public const string EmployeeCreated = "EmployeeCreated";
        public const string EmployeeUpdated = "EmployeeUpdated";
        public const string AssignmentCreated = "AssignmentCreated";
        public const string AssignmentUpdated = "AssignmentUpdated";
        public const string AssignmentEnded = "AssignmentEnded";
        public const string AssignmentDeleted = "AssignmentDeleted";
        public const string TeachersImported = "TeachersImported";
    }
}
