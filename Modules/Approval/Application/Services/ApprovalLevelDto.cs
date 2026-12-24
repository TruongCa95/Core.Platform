using Domain.Enums;

namespace Modules.Approval.Application.Services
{
    /// <summary>A level as the editor sends and reads it. The order is the position in the list (1-based); StepKey is kept when given.</summary>
    public sealed class ApprovalLevelDto
    {
        public Guid? StepKey { get; set; }

        public string Label { get; set; } = string.Empty;

        public ApprovalAssignmentMode AssignmentMode { get; set; } = ApprovalAssignmentMode.SpecificUser;

        public List<Guid> UserIds { get; set; } = new();

        public List<string> RoleCodes { get; set; } = new();

        public string? ResolverCode { get; set; }

        public ApprovalScopePolicy ScopePolicy { get; set; } = ApprovalScopePolicy.RequestUnit;

        public Guid? ScopeOrgUnitId { get; set; }

        public ApprovalSelectionPolicy SelectionPolicy { get; set; } = ApprovalSelectionPolicy.AssignedSingle;

        public ApprovalTieBreak TieBreak { get; set; } = ApprovalTieBreak.None;

        public int PoolCap { get; set; } = 10;
    }
}
