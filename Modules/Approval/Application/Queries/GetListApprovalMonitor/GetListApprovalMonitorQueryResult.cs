using Domain.Enums;

namespace Modules.Approval.Application.Queries.GetListApprovalMonitor
{
    public sealed class GetListApprovalMonitorQueryResult
    {
        public Guid InstanceId { get; set; }

        public string ProcessType { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public ApprovalInstanceStatus Status { get; set; }

        public int AttemptNo { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public DateTime SubmittedAt { get; set; }

        public string SubmittedByName { get; set; } = string.Empty;

        public int UnitCount { get; set; }

        /// <summary>Label of the level now waiting, if any.</summary>
        public string? CurrentLevelLabel { get; set; }

        public bool NeedsAssignment { get; set; }
    }
}
