using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.RetireApprovalVersion
{
    /// <summary>Stops a published version being used by new requests. Requests already running keep their pinned version.</summary>
    public sealed class RetireApprovalVersionCommand : IRequest<ApprovalDraftResult>
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }

        public int ExpectedVersion { get; set; }
    }
}
