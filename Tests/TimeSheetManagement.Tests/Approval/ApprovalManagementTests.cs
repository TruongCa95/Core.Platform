using BuildingBlocks.Models;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalManagementTests
{
    private readonly ApprovalHarness _h = new();

    public ApprovalManagementTests()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.ActHolders[OtherCenter] = new List<Guid> { Carol };
        _h.Directory.ManageHolders.Add(Manager);
        _h.Current.UserId = Manager;
    }

    private async Task<Guid> BlockedAsync()
    {
        // Two eligible holders on an AssignedSingle role level: ambiguous, so a manager must assign.
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob, Carol };
        await _h.PublishAsync(new[] { RoleLevel("L1", "APPROVER") });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        return (await _h.StartAsync()).InstanceId;
    }

    [Fact]
    public async Task AManagerAssignsAnEligiblePersonAndTheRequestMovesOn()
    {
        var instanceId = await BlockedAsync();
        var task = await _h.OpenTaskAsync(instanceId);
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
        using (var s = _h.Scope())
        {
            var run = await s.Runtime.AssignAsync(task.Id, task.Version, Bob, "covers the center");
            await s.UnitOfWork.CompleteAsync();
            Assert.Equal(ApprovalInstanceStatus.InProgress, run.Result.Status);
        }
        var after = await _h.OpenTaskAsync(instanceId);
        Assert.Equal(ApprovalTaskStatus.Pending, after.Status);
        Assert.Equal(new[] { Bob }, await _h.CandidatesAsync(after.Id));
        Assert.Contains(Bob, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task AssigningNeedsAReasonAnEligiblePersonAndNeverYourself()
    {
        var instanceId = await BlockedAsync();
        var task = await _h.OpenTaskAsync(instanceId);
        using var s = _h.Scope();
        await Assert.ThrowsAsync<ArgumentException>(() => s.Runtime.AssignAsync(task.Id, task.Version, Bob, " "));
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => s.Runtime.AssignAsync(task.Id, task.Version, Dave, "why"));
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => s.Runtime.AssignAsync(task.Id, task.Version, Manager, "why"));
    }

    [Fact]
    public async Task ReassigningRemovesTheOldCandidateButKeepsTheHistory()
    {
        var instanceId = await BlockedAsync();
        var task = await _h.OpenTaskAsync(instanceId);
        using (var s = _h.Scope())
        {
            await s.Runtime.AssignAsync(task.Id, task.Version, Bob, "first");
            await s.UnitOfWork.CompleteAsync();
        }
        var again = await _h.OpenTaskAsync(instanceId);
        using (var s = _h.Scope())
        {
            await s.Runtime.AssignAsync(again.Id, again.Version, Carol, "second");
            await s.UnitOfWork.CompleteAsync();
        }
        Assert.Equal(new[] { Carol }, await _h.CandidatesAsync(task.Id));
        Assert.Contains(Bob, await _h.CandidatesAsync(task.Id, currentOnly: false));
    }

    [Fact]
    public async Task ChangingTheUnitsReResolvesTheOpenLevelAndRecordsWhy()
    {
        var instanceId = await BlockedAsync();
        var instance = await _h.InstanceAsync(instanceId);
        _h.Directory.RoleHolders[("APPROVER", OtherCenter)] = new List<Guid> { Carol };
        using (var s = _h.Scope())
        {
            await s.Runtime.SetUnitsAsync(instanceId, instance.Version, new[] { OtherCenter }, "belongs to the other center");
            await s.UnitOfWork.CompleteAsync();
        }
        var task = await _h.OpenTaskAsync(instanceId);
        Assert.Equal(ApprovalTaskStatus.Pending, task.Status);
        Assert.Equal(new[] { Carol }, await _h.CandidatesAsync(task.Id));
        using var check = _h.Scope();
        var units = await check.UnitOfWork.ApprovalInstanceUnits.GetAll().Where(u => u.InstanceId == instanceId).ToListAsync();
        Assert.Equal(new[] { OtherCenter }, units.Select(u => u.OrgUnitId));
        Assert.Equal(ApprovalUnitSource.Manual, units[0].Source);
        Assert.True(await check.UnitOfWork.ApprovalActions.GetAll().AnyAsync(a => a.InstanceId == instanceId && a.Kind == ApprovalActionKind.UnitsSet));
    }

    [Fact]
    public async Task ManualUnitsMustBeKnownUnitsAndNotTooMany()
    {
        var instanceId = await BlockedAsync();
        var instance = await _h.InstanceAsync(instanceId);
        using var s = _h.Scope();
        await Assert.ThrowsAsync<ArgumentException>(() => s.Runtime.SetUnitsAsync(instanceId, instance.Version, new[] { Guid.NewGuid() }, "unknown"));
        await Assert.ThrowsAsync<ArgumentException>(() => s.Runtime.SetUnitsAsync(instanceId, instance.Version, Array.Empty<Guid>(), "none"));
    }

    [Fact]
    public async Task RejectBackEndsAnApplyFailedRequestWithAReasonAndTellsTheBusiness()
    {
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        var start = await _h.StartAsync();
        _h.RefuseCompletion = true;
        await _h.ApproveAsync((await _h.OpenTaskAsync(start.InstanceId)).Id, Bob);
        var instance = await _h.InstanceAsync(start.InstanceId);
        Assert.Equal(ApprovalInstanceStatus.ApplyFailed, instance.Status);
        _h.Current.UserId = Manager;
        using (var s = _h.Scope())
        {
            await Assert.ThrowsAsync<ArgumentException>(() => s.Runtime.RejectBackAsync(start.InstanceId, instance.Version, " "));
            var run = await s.Runtime.RejectBackAsync(start.InstanceId, instance.Version, "business refused");
            await s.UnitOfWork.CompleteAsync();
            Assert.Equal(ApprovalInstanceStatus.Rejected, run.Result.Status);
        }
        Assert.Single(_h.Adapter.Rejected);
        Assert.Contains(Subject, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task ManagementActionsWithAStaleInstanceVersionAreConflicts()
    {
        var instanceId = await BlockedAsync();
        var instance = await _h.InstanceAsync(instanceId);
        using var s = _h.Scope();
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => s.Runtime.CancelAsync(instanceId, instance.Version + 3, "x"));
    }
}
