using BuildingBlocks.Audit;
using Domain.Entities.Organization;
using Modules.Organization.Application.Messages;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Services
{
    /// <summary>
    /// Words the changes of Organization in Vietnamese and hands them to the audit trail. The module keeps no log of its own;
    /// the lines are staged in the handler's unit of work and saved by its single CompleteAsync.
    /// </summary>
    public sealed class OrganizationAuditLog
    {
        private const string EmployeesRoute = "/employees";
        private readonly IAuditTrail _audit;

        public OrganizationAuditLog(IAuditTrail audit) => _audit = audit;

        public Task PositionAsync(Position position, string? before, bool created, CancellationToken cancellationToken) =>
            _audit.RecordAsync(new AuditRecord(
                OrganizationAuthorizationCatalog.ModuleCode, nameof(Position), position.Id.ToString(),
                created ? AuditActions.PositionCreated : AuditActions.PositionUpdated,
                string.Format(created ? OrganizationMessages.AuditPositionCreated : OrganizationMessages.AuditPositionUpdated, position.Name, position.Code),
                Before: before, After: Describe(position)), cancellationToken);

        public Task EmployeeAsync(Employee employee, string? before, bool created, CancellationToken cancellationToken) =>
            _audit.RecordAsync(new AuditRecord(
                OrganizationAuthorizationCatalog.ModuleCode, nameof(Employee), employee.Id.ToString(),
                created ? AuditActions.EmployeeCreated : AuditActions.EmployeeUpdated,
                string.Format(created ? OrganizationMessages.AuditEmployeeCreated : OrganizationMessages.AuditEmployeeUpdated, employee.Code, employee.FullName),
                SubjectEmployeeId: employee.Id, Before: before, After: Describe(employee)), cancellationToken);

        /// <summary>One line for a created, changed, ended or deleted assignment; the employee is told on the "employees" page.</summary>
        public Task AssignmentAsync(AssignmentChange change, EmployeeAssignment assignment, string employeeName, string positionName,
            string? before, CancellationToken cancellationToken)
        {
            var (action, summary) = change switch
            {
                AssignmentChange.Created => (AuditActions.AssignmentCreated,
                    string.Format(OrganizationMessages.AuditAssignmentCreated, employeeName, positionName, assignment.EffectiveFrom)),
                AssignmentChange.Ended => (AuditActions.AssignmentEnded,
                    string.Format(OrganizationMessages.AuditAssignmentEnded, employeeName, positionName, assignment.EffectiveTo)),
                AssignmentChange.Deleted => (AuditActions.AssignmentDeleted,
                    string.Format(OrganizationMessages.AuditAssignmentDeleted, employeeName, positionName)),
                _ => (AuditActions.AssignmentUpdated, string.Format(OrganizationMessages.AuditAssignmentUpdated, employeeName, positionName))
            };
            return _audit.RecordAsync(new AuditRecord(
                OrganizationAuthorizationCatalog.ModuleCode, nameof(EmployeeAssignment), assignment.Id.ToString(), action, summary,
                assignment.OrgUnitId, assignment.EmployeeId, before, change == AssignmentChange.Deleted ? null : Describe(assignment, positionName),
                assignment.Note, new AuditNotice(OrganizationMessages.NoticeType, OrganizationMessages.NoticeTitle, summary, EmployeesRoute)),
                cancellationToken);
        }

        public Task ImportedAsync(int employees, int assignments, CancellationToken cancellationToken) =>
            _audit.RecordAsync(new AuditRecord(
                OrganizationAuthorizationCatalog.ModuleCode, nameof(Employee), null, AuditActions.TeachersImported,
                string.Format(OrganizationMessages.AuditImported, employees, assignments)), cancellationToken);

        public static string Describe(Position position) => string.Format(OrganizationMessages.AuditPositionState,
            position.Code, position.Name, position.IsTeaching ? OrganizationMessages.AuditTeachingYes : OrganizationMessages.AuditTeachingNo,
            position.DisplayOrder, position.IsActive ? OrganizationMessages.AuditActiveYes : OrganizationMessages.AuditActiveNo);

        public static string Describe(Employee employee) => string.Format(OrganizationMessages.AuditEmployeeState,
            employee.Code, employee.FullName, employee.Status,
            employee.UserId == null ? OrganizationMessages.AuditLoginNone : OrganizationMessages.AuditLoginLinked);

        public static string Describe(EmployeeAssignment assignment, string positionName) => string.Format(OrganizationMessages.AuditAssignmentState,
            positionName, assignment.EffectiveFrom,
            assignment.EffectiveTo is { } to ? to.ToString(OrganizationMessages.AuditAssignmentDateFormat) : OrganizationMessages.AuditAssignmentOpenEnded);
    }
}
