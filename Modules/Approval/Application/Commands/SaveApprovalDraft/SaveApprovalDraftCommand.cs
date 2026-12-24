using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.SaveApprovalDraft
{
    /// <summary>Replaces the draft's submission policy and levels (add, remove and reorder are just a different list). <see cref="ExpectedVersion"/> is the token the client last saw.</summary>
    public sealed class SaveApprovalDraftCommand : IRequest<ApprovalDraftResult>
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }

        public int ExpectedVersion { get; set; }

        public bool AllowSelfSubmit { get; set; } = true;

        public bool AllowOnBehalf { get; set; }

        public List<string> OnBehalfReasonCodes { get; set; } = new();

        public bool OnBehalfRequiresNote { get; set; } = true;

        public List<ApprovalLevelDto> Levels { get; set; } = new();
    }
}
