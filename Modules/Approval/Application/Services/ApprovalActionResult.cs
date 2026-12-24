using Domain.Enums;

namespace Modules.Approval.Application.Services
{
    /// <summary>What a task or request action returns to the client.</summary>
    public sealed class ApprovalActionResult
    {
        public Guid InstanceId { get; set; }

        public ApprovalInstanceStatus Status { get; set; }

        public int InstanceVersion { get; set; }

        /// <summary>The task now waiting for somebody (the next level, or the same one after a re-resolution); null when none.</summary>
        public Guid? NextTaskId { get; set; }

        public ApprovalTaskStatus? NextTaskStatus { get; set; }

        /// <summary>The same idempotency key had already been applied; this is the first result.</summary>
        public bool AlreadyApplied { get; set; }

        /// <summary>Why the final apply was refused (status ApplyFailed).</summary>
        public string? ApplyFailureReason { get; set; }
    }
}
