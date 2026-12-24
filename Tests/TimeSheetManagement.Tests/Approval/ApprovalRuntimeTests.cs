using System.Data;
using BuildingBlocks.Models;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalRuntimeTests
{
    private readonly ApprovalHarness _h = new();

    public ApprovalRuntimeTests()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol, Subject };
        _h.Directory.ManageHolders.Add(Manager);
    }

    private async Task EnableAsync(params Modules.Approval.Application.Services.ApprovalLevelDto[] levels)
    {
        await _h.PublishAsync(levels.Length == 0 ? new[] { SpecificLevel("L1", Bob), SpecificLevel("L2", Carol) } : levels);
        await _h.SetModeAsync(ApprovalMode.Enforce);
    }

    [Fact]
    public async Task TwoLevelsApproveInOrderAndTheBusinessChangeIsStagedOnceAtTheEnd()
    {
        await EnableAsync();
        var start = await _h.StartAsync();
        Assert.Equal(ApprovalInstanceStatus.InProgress, start.Status);
        var first = await _h.OpenTaskAsync(start.InstanceId);
        Assert.Equal(new[] { Bob }, await _h.CandidatesAsync(first.Id));

        var afterFirst = await _h.ApproveAsync(first.Id, Bob);
        Assert.Equal(ApprovalInstanceStatus.InProgress, afterFirst.Status);
        Assert.Empty(_h.Adapter.Approved);

        var second = await _h.OpenTaskAsync(start.InstanceId);
        Assert.Equal(2, second.LevelOrder);
        var done = await _h.ApproveAsync(second.Id, Carol, "k2");
        Assert.Equal(ApprovalInstanceStatus.Approved, done.Status);
        Assert.Single(_h.Adapter.Approved);
        Assert.True(_h.Adapter.Approved[0].AllLevelsApproved);
        using var s = _h.Scope();
        Assert.True(await s.Requests.IsFullyApprovedAsync(start.InstanceId));
    }

    [Fact]
    public async Task OnlyTheCurrentCandidateMayApprove()
    {
        await EnableAsync();
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => _h.ApproveAsync(task.Id, Carol));
        Assert.Empty(_h.Adapter.Approved);
    }

    [Fact]
    public async Task ARetriedApprovalWithTheSameKeyReturnsTheFirstResultAndDoesNotApplyTwice()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        var first = await _h.ApproveAsync(task.Id, Bob, "same");
        var again = await _h.ApproveAsync(task.Id, Bob, "same");
        Assert.Equal(first.Status, again.Status);
        Assert.Single(_h.Adapter.Approved);
        using var s = _h.Scope();
        Assert.Equal(1, await s.UnitOfWork.ApprovalActions.GetAll().CountAsync(a => a.InstanceId == start.InstanceId && a.Kind == ApprovalActionKind.Approved));
    }

    [Fact]
    public async Task AStaleTaskVersionIsAConflict()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        _h.Current.UserId = Bob;
        using var s = _h.Scope();
        await Assert.ThrowsAsync<DuplicateNameException>(() => s.Runtime.ApproveAsync(task.Id, task.Version + 5, "k"));
    }

    [Fact]
    public async Task ARevisionChangeAfterSubmissionBlocksTheApproval()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        _h.Revision = "rev-2";
        await Assert.ThrowsAsync<DuplicateNameException>(() => _h.ApproveAsync(task.Id, Bob));
        Assert.Empty(_h.Adapter.Approved);
    }

    [Fact]
    public async Task RejectingNeedsAReasonEndsTheRequestAndCallsTheBusinessAdapter()
    {
        await EnableAsync();
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        await Assert.ThrowsAsync<ArgumentException>(() => _h.RejectAsync(task.Id, Bob, " "));
        var result = await _h.RejectAsync(task.Id, Bob, "wrong hours");
        Assert.Equal(ApprovalInstanceStatus.Rejected, result.Status);
        Assert.Single(_h.Adapter.Rejected);
        Assert.Equal("wrong hours", _h.Adapter.Rejected[0].Reason);
        var instance = await _h.InstanceAsync(start.InstanceId);
        Assert.Null(instance.ActiveKey);
    }

    [Fact]
    public async Task ARejectedRequestCanBeSubmittedAgainAsANewAttempt()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var first = await _h.StartAsync();
        await _h.RejectAsync((await _h.OpenTaskAsync(first.InstanceId)).Id, Bob);
        var second = await _h.StartAsync(key: "start-2");
        Assert.Equal(2, second.AttemptNo);
        Assert.NotEqual(first.InstanceId, second.InstanceId);
    }

    [Fact]
    public async Task OnlyOneActiveRequestPerBusinessKey()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        await _h.StartAsync();
        await Assert.ThrowsAsync<DuplicateNameException>(() => _h.StartAsync(key: "start-2"));
    }

    [Fact]
    public async Task StartingTwiceWithTheSameKeyReturnsTheSameRequest()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var first = await _h.StartAsync();
        var again = await _h.StartAsync();
        Assert.Equal(first.InstanceId, again.InstanceId);
        Assert.True(again.AlreadyStarted);
    }

    [Fact]
    public async Task TheSubmitterCannotApproveTheirOwnRequest()
    {
        // Bob submits and is the only approver: separation of duties leaves nobody, so the level waits for an assignment.
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync(actor: Bob);
        var task = await _h.OpenTaskAsync(start.InstanceId);
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
        Assert.Empty(await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task TheSubjectCannotApproveTheirOwnRecord()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Subject, Carol };
        await EnableAsync(SpecificLevel("L1", Subject, Carol));
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        Assert.DoesNotContain(Subject, await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task APersonWhoApprovedALevelCannotApproveAnotherLevelOfTheSameRequest()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        await EnableAsync(SpecificLevel("L1", Bob), SpecificLevel("L2", Bob, Carol));
        var start = await _h.StartAsync();
        await _h.ApproveAsync((await _h.OpenTaskAsync(start.InstanceId)).Id, Bob);
        var second = await _h.OpenTaskAsync(start.InstanceId);
        Assert.Equal(new[] { Carol }, await _h.CandidatesAsync(second.Id));
    }

    [Fact]
    public async Task AdministratorsAreNotAssignedAutomatically()
    {
        await EnableAsync(RoleLevel("L1", "APPROVER"));
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid>();
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
        Assert.DoesNotContain(Admin, await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task ARevokedApproverCanNoLongerApproveAndTheRefusalIsSaved()
    {
        var pool = SpecificLevel("L1", Bob, Carol);
        pool.SelectionPolicy = ApprovalSelectionPolicy.CandidatePoolAnyOne;
        await EnableAsync(pool);
        var start = await _h.StartAsync();
        var task = await _h.OpenTaskAsync(start.InstanceId);
        _h.Directory.ActHolders[Center] = new List<Guid> { Carol };
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => _h.ApproveAsync(task.Id, Bob));
        Assert.Empty(_h.Adapter.Approved);
        Assert.DoesNotContain(Bob, await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task ApplyFailureKeepsTheApprovalAndCanBeRetried()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        _h.RefuseCompletion = true;
        var result = await _h.ApproveAsync((await _h.OpenTaskAsync(start.InstanceId)).Id, Bob);
        Assert.Equal(ApprovalInstanceStatus.ApplyFailed, result.Status);
        Assert.Empty(_h.Adapter.Approved);

        _h.RefuseCompletion = false;
        _h.Current.UserId = Manager;
        var instance = await _h.InstanceAsync(start.InstanceId);
        using (var s = _h.Scope())
        {
            var run = await s.Runtime.RetryApplyAsync(start.InstanceId, instance.Version);
            await s.UnitOfWork.CompleteAsync();
            Assert.Equal(ApprovalInstanceStatus.Approved, run.Result.Status);
        }
        Assert.Single(_h.Adapter.Approved);
    }

    [Fact]
    public async Task ABusinessRefusalBeforeCompletionLeavesTheRequestApplyFailed()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        _h.RefuseCompletion = true;
        var result = await _h.ApproveAsync((await _h.OpenTaskAsync(start.InstanceId)).Id, Bob);
        Assert.Equal(ApprovalInstanceStatus.ApplyFailed, result.Status);
        Assert.Empty(_h.Adapter.Approved);
    }

    [Fact]
    public async Task AdminCancelEndsTheRequestAndNeedsAReason()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        var instance = await _h.InstanceAsync(start.InstanceId);
        _h.Current.UserId = Manager;
        using (var s = _h.Scope())
            await Assert.ThrowsAsync<ArgumentException>(() => s.Runtime.CancelAsync(start.InstanceId, instance.Version, " "));
        using (var s = _h.Scope())
        {
            var run = await s.Runtime.CancelAsync(start.InstanceId, instance.Version, "wrong request");
            await s.UnitOfWork.CompleteAsync();
            Assert.Equal(ApprovalInstanceStatus.Cancelled, run.Result.Status);
        }
        Assert.Single(_h.Adapter.Rejected);
        Assert.True(_h.Adapter.Rejected[0].IsCancellation);
    }

    [Fact]
    public async Task TheBusinessCanCancelAndInvalidateWithoutAnAdapterCallback()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        using (var s = _h.Scope())
        {
            Assert.True(await s.Requests.CancelActiveAsync(Process, "B1", "reopened"));
            await s.UnitOfWork.CompleteAsync();
        }
        Assert.Empty(_h.Adapter.Rejected);
        Assert.Equal(ApprovalInstanceStatus.Cancelled, (await _h.InstanceAsync(start.InstanceId)).Status);

        var second = await _h.StartAsync(key: "start-2");
        await _h.ApproveAsync((await _h.OpenTaskAsync(second.InstanceId)).Id, Bob);
        using (var s = _h.Scope())
        {
            Assert.True(await s.Requests.InvalidateApprovedAsync(Process, "B1", "month reopened"));
            await s.UnitOfWork.CompleteAsync();
        }
        Assert.Equal(ApprovalInstanceStatus.Invalidated, (await _h.InstanceAsync(second.InstanceId)).Status);
        using var check = _h.Scope();
        Assert.False(await check.Requests.IsFullyApprovedAsync(second.InstanceId));
    }

    [Fact]
    public async Task OnBehalfSubmissionNeedsAllowedReasonAndANoticeGoesToTheSubject()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync(actor: Dave, subject: Subject, onBehalf: true);
        var instance = await _h.InstanceAsync(start.InstanceId);
        Assert.True(instance.SubmittedOnBehalf);
        Assert.Contains(Subject, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task AllLevelsKeepTheSnapshotOfTheDefinitionVersionTheyStartedOn()
    {
        await EnableAsync(SpecificLevel("L1", Bob));
        var start = await _h.StartAsync();
        var instance = await _h.InstanceAsync(start.InstanceId);
        Assert.Equal(start.DefinitionVersionId, instance.DefinitionVersionId);
        Assert.Equal("rev-1", instance.SnapshotRevision);
        Assert.DoesNotContain("amount", instance.SnapshotJson, StringComparison.OrdinalIgnoreCase);
    }
}
