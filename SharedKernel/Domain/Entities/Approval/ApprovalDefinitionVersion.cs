using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>One immutable-once-published version of a definition, with its submission policy.</summary>
    public class ApprovalDefinitionVersion : BaseEntity
    {
        public Guid DefinitionId { get; set; }

        public int VersionNo { get; set; }

        public ApprovalVersionStatus Status { get; set; } = ApprovalVersionStatus.Draft;

        public bool AllowSelfSubmit { get; set; } = true;

        public bool AllowOnBehalf { get; set; }

        /// <summary>Comma separated reason codes a proxy may give (UNAVAILABLE, OTHER).</summary>
        public string OnBehalfReasonCodes { get; set; } = string.Empty;

        public bool OnBehalfRequiresNote { get; set; } = true;

        public DateTime? PublishedAt { get; set; }

        public Guid? PublishedById { get; set; }

        public DateTime? RetiredAt { get; set; }

        public int Version { get; set; } = 1;
    }
}
