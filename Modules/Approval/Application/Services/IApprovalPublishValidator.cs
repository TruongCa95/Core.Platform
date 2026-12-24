using Domain.Entities.Approval;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>Full server-side validation of a draft before it is published (doc 02 §3.1).</summary>
    public interface IApprovalPublishValidator
    {
        Task<ApprovalPublishReport> ValidateAsync(IApprovalProcess process, Guid? definitionUnitId, ApprovalDefinitionVersion version, IReadOnlyList<ApprovalLevel> levels,
            IReadOnlyList<ApprovalSimulationSample> samples, CancellationToken cancellationToken = default);
    }
}
