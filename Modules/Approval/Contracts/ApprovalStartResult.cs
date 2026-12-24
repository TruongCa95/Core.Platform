using Domain.Enums;

namespace Modules.Approval.Contracts
{
    /// <param name="AlreadyStarted">The same idempotency key started this attempt before; nothing new was staged.</param>
    public sealed record ApprovalStartResult(
        Guid InstanceId, ApprovalInstanceStatus Status, int AttemptNo, Guid DefinitionVersionId, bool AlreadyStarted = false);
}
