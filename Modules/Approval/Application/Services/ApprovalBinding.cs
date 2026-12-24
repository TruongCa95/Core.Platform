using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <summary>The published definition version a request runs on, with its ordered levels.</summary>
    public sealed record ApprovalBinding(ApprovalDefinition Definition, ApprovalDefinitionVersion Version, IReadOnlyList<ApprovalLevel> Levels);
}
