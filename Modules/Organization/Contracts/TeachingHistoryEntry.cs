namespace Modules.Organization.Contracts
{
    /// <param name="TeacherId">A user id of the tenant.</param>
    /// <param name="OrgUnitId">The unit of the class; null when the class has no unit yet.</param>
    /// <param name="FirstDay">The first day they taught or were scheduled there; null when only named as class teacher.</param>
    /// <param name="ClassCreatedOn">When the class was created (the fallback start of the assignment).</param>
    public sealed record TeachingHistoryEntry(Guid TeacherId, Guid? OrgUnitId, DateTime? FirstDay, DateTime ClassCreatedOn);
}
