using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.SimulateApprovalVersion
{
    public sealed class SimulateApprovalVersionQueryResult
    {
        /// <summary>One entry per sample, in the order sent.</summary>
        public List<List<ApprovalSimulationLevel>> Samples { get; set; } = new();
    }
}
