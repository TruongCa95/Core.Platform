using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>
    /// The Off / Shadow / Enforce switch of a process for the whole tenant or one unit, and the months it applies to.
    /// No row means Off; a unit row overrides the tenant row.
    /// </summary>
    public class ApprovalProcessSetting : BaseEntity
    {
        public string ProcessType { get; set; } = string.Empty;

        /// <summary><c>TENANT</c> or the unit id: a non-null key, so "no unit" can be unique.</summary>
        public string ScopeKey { get; set; } = string.Empty;

        public Guid? OrgUnitId { get; set; }

        public ApprovalMode Mode { get; set; } = ApprovalMode.Off;

        public int? EnabledFromYear { get; set; }

        public int? EnabledFromMonth { get; set; }

        public int? EnabledToYear { get; set; }

        public int? EnabledToMonth { get; set; }

        /// <summary>Concurrency token, raised on every change.</summary>
        public int Version { get; set; } = 1;
    }
}
