using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>One ordered step of a version. Copied by value into the version it belongs to; never edited once published.</summary>
    public class ApprovalLevel : BaseEntity
    {
        public Guid DefinitionVersionId { get; set; }

        /// <summary>Stable across versions when a version is copied.</summary>
        public Guid StepKey { get; set; } = Guid.NewGuid();

        public int Order { get; set; }

        public string Label { get; set; } = string.Empty;

        public ApprovalAssignmentMode AssignmentMode { get; set; } = ApprovalAssignmentMode.SpecificUser;

        /// <summary>Ordered, comma separated user ids (SpecificUser), at most 10; the order is the tie-break order.</summary>
        public string UserIds { get; set; } = string.Empty;

        /// <summary>Comma separated tenant role codes chosen in the editor (data).</summary>
        public string RoleCodes { get; set; } = string.Empty;

        public string? ResolverCode { get; set; }

        public ApprovalScopePolicy ScopePolicy { get; set; } = ApprovalScopePolicy.RequestUnit;

        public Guid? ScopeOrgUnitId { get; set; }

        public ApprovalSelectionPolicy SelectionPolicy { get; set; } = ApprovalSelectionPolicy.AssignedSingle;

        public ApprovalTieBreak TieBreak { get; set; } = ApprovalTieBreak.None;

        public int PoolCap { get; set; } = 10;
    }
}
