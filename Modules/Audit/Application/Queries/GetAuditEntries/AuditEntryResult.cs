namespace Modules.Audit.Application.Queries.GetAuditEntries
{
    public sealed record AuditEntryResult(
        Guid Id, DateTime OccurredAtUtc, Guid? ActorUserId, string ActorName, string Module, string EntityType, string? EntityKey,
        string Action, string Summary, string? Before, string? After, string? Reason, Guid? OrgUnitId, Guid? SubjectEmployeeId, string? SubjectEmployeeName);
}
