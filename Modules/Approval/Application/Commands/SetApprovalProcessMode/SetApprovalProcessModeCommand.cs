using Domain.Enums;
using MediatR;

namespace Modules.Approval.Application.Commands.SetApprovalProcessMode
{
    /// <summary>
    /// Sets Off, Shadow or Enforce for a process in the tenant (OrgUnitId null) or one unit, and the months it applies to.
    /// Enforce needs a start month and a published definition for the scope. Refused for a process nobody registered.
    /// </summary>
    public sealed class SetApprovalProcessModeCommand : IRequest<SetApprovalProcessModeResult>
    {
        public string ProcessType { get; set; } = string.Empty;

        public Guid? OrgUnitId { get; set; }

        public ApprovalMode Mode { get; set; }

        public int? EnabledFromYear { get; set; }

        public int? EnabledFromMonth { get; set; }

        public int? EnabledToYear { get; set; }

        public int? EnabledToMonth { get; set; }

        /// <summary>The token of the existing setting the client saw; null when it saw none.</summary>
        public int? ExpectedVersion { get; set; }
    }
}
