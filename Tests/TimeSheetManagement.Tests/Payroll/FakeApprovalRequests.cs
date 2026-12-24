using Domain.Enums;
using Modules.Approval.Contracts;

namespace TimeSheetManagement.Tests.Payroll;

/// <summary>A stand-in for the approval engine: only the held teacher and the active request are configurable.</summary>
public sealed class FakeApprovalRequests : IApprovalRequests
{
    public Guid? Held { get; set; }
    public bool HasActive { get; set; }

    public Task<IReadOnlyList<ApprovalHold>> GetHeldAsync(string processType, int year, int month, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ApprovalHold>>(Held is Guid teacher ? new[] { new ApprovalHold("TS:x", teacher) } : Array.Empty<ApprovalHold>());

    public Task<ApprovalActiveInstance?> GetActiveAsync(string processType, string businessKey, CancellationToken cancellationToken = default) =>
        Task.FromResult<ApprovalActiveInstance?>(HasActive
            ? new ApprovalActiveInstance(Guid.NewGuid(), processType, businessKey, ApprovalInstanceStatus.InProgress, 1, 2026, 11, null, Guid.NewGuid(), Guid.NewGuid(), "r", null, 1)
            : null);

    public Task<ApprovalMode> GetModeAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default) => Task.FromResult(ApprovalMode.Off);
    public Task<bool> IsEnabledAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task<ApprovalStartResult> StartAsync(ApprovalSubmitContext context, string idempotencyKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ApprovalActiveInstance?> GetLatestAsync(string processType, string businessKey, CancellationToken cancellationToken = default) => Task.FromResult<ApprovalActiveInstance?>(null);
    public Task<bool> CancelActiveAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task<bool> InvalidateApprovedAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task<bool> IsFullyApprovedAsync(Guid instanceId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task<IReadOnlyDictionary<string, ApprovalActiveInstance>> GetLatestDescribedAsync(string processType, IReadOnlyCollection<string> businessKeys, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<string, ApprovalActiveInstance>>(new Dictionary<string, ApprovalActiveInstance>());
    public Task<bool> RecordShadowAsync(string processType, ApprovalSubject subject, Guid actorUserId, CancellationToken cancellationToken = default) => Task.FromResult(false);
}
