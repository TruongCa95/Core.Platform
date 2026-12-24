using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.CreateApprovalDefinition
{
    /// <summary>Creates the definition of a process for the tenant (OrgUnitId null) or for one unit, with an empty draft version 1.</summary>
    public sealed class CreateApprovalDefinitionCommand : IRequest<ApprovalDraftResult>
    {
        public string ProcessType { get; set; } = string.Empty;

        public Guid? OrgUnitId { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
