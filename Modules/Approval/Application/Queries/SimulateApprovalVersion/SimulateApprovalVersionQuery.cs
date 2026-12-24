using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.SimulateApprovalVersion
{
    /// <summary>Who would get each level for sample requests (chosen by ids; no business data is read). Saves nothing.</summary>
    public sealed class SimulateApprovalVersionQuery : IRequest<SimulateApprovalVersionQueryResult>
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }

        public List<ApprovalSimulationSample> Samples { get; set; } = new();
    }
}
