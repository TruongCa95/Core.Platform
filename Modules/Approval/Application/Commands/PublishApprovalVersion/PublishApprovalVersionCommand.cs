using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.PublishApprovalVersion
{
    /// <summary>
    /// Validates and publishes a draft; the previously published version is retired. Never changes the mode of the process.
    /// Samples (who the request is about and its units) are simulated; warnings must be acknowledged.
    /// </summary>
    public sealed class PublishApprovalVersionCommand : IRequest<ApprovalDraftResult>
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }

        public int ExpectedVersion { get; set; }

        public bool AcknowledgeWarnings { get; set; }

        public List<ApprovalSimulationSample> Samples { get; set; } = new();
    }
}
