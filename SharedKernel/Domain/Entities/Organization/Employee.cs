using Domain.Enums;

namespace Domain.Entities.Organization
{
    /// <summary>
    /// One person of the tenant (HR extension, Phase 1): one record however many units and positions they work in.
    /// A person may have no login (receptionist, secretary): <see cref="UserId"/> is then null. A login belongs to at
    /// most one employee of the tenant.
    /// </summary>
    public class Employee : BaseEntity
    {
        /// <summary>Unique per tenant; tells people without a login apart.</summary>
        public string Code { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        /// <summary>The Auth service account (a user id of the tenant), or null without a login.</summary>
        public Guid? UserId { get; set; }

        public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

        public string? Note { get; set; }
    }
}
