using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.CopyApprovalVersion
{
    /// <summary>Copies a published or retired version into a new draft (the only way to "edit" it).</summary>
    public sealed class CopyApprovalVersionCommand : IRequest<ApprovalDraftResult>
    {
        public Guid DefinitionId { get; set; }

        public Guid FromVersionId { get; set; }
    }
}
