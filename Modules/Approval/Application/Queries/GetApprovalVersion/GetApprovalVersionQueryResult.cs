using Domain.Enums;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetApprovalVersion
{
    public sealed class GetApprovalVersionQueryResult
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }

        public int VersionNo { get; set; }

        public ApprovalVersionStatus Status { get; set; }

        public string ProcessType { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public Guid? OrgUnitId { get; set; }

        public bool AllowSelfSubmit { get; set; }

        public bool AllowOnBehalf { get; set; }

        public List<string> OnBehalfReasonCodes { get; set; } = new();

        public bool OnBehalfRequiresNote { get; set; }

        /// <summary>Send as <c>expectedVersion</c> when saving, publishing or retiring.</summary>
        public int VersionToken { get; set; }

        public DateTime? PublishedAt { get; set; }

        public List<ApprovalLevelDto> Levels { get; set; } = new();

        /// <summary>Names of the users the levels list.</summary>
        public List<ApprovalUserResult> Users { get; set; } = new();
    }
}
