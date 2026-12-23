namespace BuildingBlocks.Audit
{
    /// <summary>
    /// One change to record in the audit trail. The module that makes the change fills it in; the audit module only stores it.
    /// </summary>
    /// <param name="Module">Module code of the catalog, e.g. WORK_SCHEDULE.</param>
    /// <param name="EntityType">Kind of thing changed, e.g. WorkScheduleRule.</param>
    /// <param name="EntityKey">Id or stable key of the thing changed (null when it has none).</param>
    /// <param name="Action">Machine-readable action, e.g. RuleCreated.</param>
    /// <param name="Summary">One Vietnamese sentence saying what happened (from the module's messages class).</param>
    /// <param name="OrgUnitId">Unit the change was made in; it decides who may read the line.</param>
    /// <param name="SubjectEmployeeId">The employee the change is about, if any.</param>
    /// <param name="Notice">When set, the employee (if they have a login and did not make the change) is told in the app.</param>
    /// <param name="AlsoNotifyEmployeeIds">Further employees the change affects (for example the person a session was taken from).</param>
    public sealed record AuditRecord(
        string Module, string EntityType, string? EntityKey, string Action, string Summary,
        Guid? OrgUnitId = null, Guid? SubjectEmployeeId = null, string? Before = null, string? After = null, string? Reason = null,
        AuditNotice? Notice = null, IReadOnlyList<Guid>? AlsoNotifyEmployeeIds = null);

    /// <summary>What an employee is told, and where the bell takes them (a page of the app and its query string).</summary>
    public sealed record AuditNotice(string Type, string Title, string Message, string TargetRoute, string? TargetQuery = null);

    /// <summary>
    /// The single place every module records its changes. Only stages the line in the request's unit of work, so the
    /// line is saved (or lost) together with the change it describes; the handler still calls CompleteAsync once.
    /// </summary>
    public interface IAuditTrail
    {
        Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default);
    }
}
