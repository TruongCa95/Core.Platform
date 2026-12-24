namespace Modules.Approval.Contracts
{
    /// <summary>
    /// Who a request is about and where it belongs, as decided by the owning module (never taken from the client).
    /// </summary>
    /// <param name="BusinessKey">Stable key of the business record, e.g. <c>TS:{teacherUserId}:2026-12</c> (at most 120 characters).</param>
    /// <param name="SubjectUserId">The user the request is about (separation of duties); null when none.</param>
    /// <param name="SubjectEmployeeId">The employee record, only when it exists; never fabricated.</param>
    /// <param name="DisplayName">Name shown in lists and notices.</param>
    /// <param name="InvolvedUnits">Every unit the record touches; empty when not resolved yet (the first level then needs a manual unit).</param>
    public sealed record ApprovalSubject(
        string BusinessKey, Guid? SubjectUserId, Guid? SubjectEmployeeId, string DisplayName, int Year, int Month,
        IReadOnlyList<ApprovalUnitRef> InvolvedUnits);
}
