namespace Modules.Approval.Application.Queries.GetListApprovalShadowRun
{
    public sealed class GetListApprovalShadowRunQueryResult
    {
        public Guid Id { get; set; }

        public string ProcessType { get; set; } = string.Empty;

        public string BusinessKey { get; set; } = string.Empty;

        public int Year { get; set; }

        public int Month { get; set; }

        /// <summary>WouldStart, NoBinding, NeedsAssignment or Error.</summary>
        public string Outcome { get; set; } = string.Empty;

        public IReadOnlyList<Guid> UnitIds { get; set; } = Array.Empty<Guid>();

        public Guid? DefinitionVersionId { get; set; }

        /// <summary>Ids and reason codes of the level 1 resolution, as stored (JSON).</summary>
        public string ResolutionJson { get; set; } = string.Empty;

        public DateTime OccurredAt { get; set; }
    }
}
