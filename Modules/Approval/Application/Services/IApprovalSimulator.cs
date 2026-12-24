using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <summary>Runs the resolver level by level for a sample request without saving anything (doc 05 §4).</summary>
    public interface IApprovalSimulator
    {
        Task<IReadOnlyList<ApprovalSimulationLevel>> SimulateAsync(IReadOnlyList<ApprovalLevel> levels, ApprovalSimulationSample sample, CancellationToken cancellationToken = default);
    }
}
