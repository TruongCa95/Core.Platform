namespace Modules.Approval.Application.Queries.GetListMyApprovalTask
{
    public sealed class GetListMyApprovalTaskQueryResult
    {
        public Guid TaskId { get; set; }

        /// <summary>Send as <c>taskVersion</c> when approving or rejecting.</summary>
        public int TaskVersion { get; set; }

        public Guid InstanceId { get; set; }

        public string ProcessType { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string LevelLabel { get; set; } = string.Empty;

        public int LevelOrder { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public DateTime SubmittedAt { get; set; }

        public string SubmittedByName { get; set; } = string.Empty;

        public bool SubmittedOnBehalf { get; set; }
    }
}
