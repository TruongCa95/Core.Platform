namespace Modules.Approval.Application.Services
{
    /// <summary>One level of a simulation: who would get the task and who was left out, as ids, names and reason codes.</summary>
    public sealed class ApprovalSimulationLevel
    {
        public int LevelOrder { get; set; }

        public string Label { get; set; } = string.Empty;

        /// <summary>Assigned, Pool or NeedsAssignment.</summary>
        public string Outcome { get; set; } = string.Empty;

        public string? Reason { get; set; }

        public List<ApprovalSimulationUser> Candidates { get; set; } = new();

        public List<ApprovalSimulationUser> Excluded { get; set; } = new();
    }
}
