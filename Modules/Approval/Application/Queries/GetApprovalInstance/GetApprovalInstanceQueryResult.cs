using Domain.Enums;

namespace Modules.Approval.Application.Queries.GetApprovalInstance
{
    public sealed class GetApprovalInstanceQueryResult
    {
        public Guid InstanceId { get; set; }

        public string ProcessType { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        /// <summary>Safe figures of the request (counts only, no money).</summary>
        public Dictionary<string, int> Counts { get; set; } = new();

        public ApprovalInstanceStatus Status { get; set; }

        public int AttemptNo { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public DateTime SubmittedAt { get; set; }

        public string SubmittedByName { get; set; } = string.Empty;

        public bool SubmittedOnBehalf { get; set; }

        public string? OnBehalfReasonCode { get; set; }

        public string? OnBehalfNote { get; set; }

        /// <summary>Send as <c>instanceVersion</c> when managing the request.</summary>
        public int InstanceVersion { get; set; }

        /// <summary>The open task the caller may approve or reject, if any.</summary>
        public Guid? MyTaskId { get; set; }

        public int? MyTaskVersion { get; set; }

        /// <summary>The caller holds APPROVAL.TASK_MANAGE (assign, set units, retry, reject back, cancel).</summary>
        public bool CanManage { get; set; }

        public string? BusinessRoute { get; set; }

        public string? BusinessQuery { get; set; }

        public List<UnitItem> Units { get; set; } = new();

        public List<LevelItem> Levels { get; set; } = new();

        public List<ActionItem> Actions { get; set; } = new();

        public sealed class UnitItem
        {
            public Guid OrgUnitId { get; set; }

            public string Name { get; set; } = string.Empty;

            public ApprovalUnitSource Source { get; set; }
        }

        public sealed class LevelItem
        {
            public Guid TaskId { get; set; }

            public int LevelOrder { get; set; }

            public string Label { get; set; } = string.Empty;

            public ApprovalTaskStatus Status { get; set; }

            public int TaskVersion { get; set; }

            public string? NeedsAssignmentReason { get; set; }

            public Guid? AssigneeUserId { get; set; }

            public List<CandidateItem> Candidates { get; set; } = new();
        }

        public sealed class CandidateItem
        {
            public Guid UserId { get; set; }

            public string DisplayName { get; set; } = string.Empty;

            public bool IsCurrent { get; set; }
        }

        public sealed class ActionItem
        {
            public ApprovalActionKind Kind { get; set; }

            public string Text { get; set; } = string.Empty;

            public string ActorName { get; set; } = string.Empty;

            public string? Reason { get; set; }

            public int? LevelOrder { get; set; }

            public DateTime OccurredAt { get; set; }
        }
    }
}
