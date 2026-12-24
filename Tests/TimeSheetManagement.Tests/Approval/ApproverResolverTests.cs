using BuildingBlocks.Identity;
using Domain.Enums;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApproverResolverTests
{
    private readonly ApprovalHarness _h = new();

    private async Task<(Guid InstanceId, Domain.Entities.Approval.ApprovalTask Task)> StartWithAsync(Modules.Approval.Application.Services.ApprovalLevelDto level, params Guid[] units)
    {
        _h.InvolvedUnits.Clear();
        _h.InvolvedUnits.AddRange(units.Length == 0 ? new[] { Center } : units);
        await _h.PublishAsync(new[] { level });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        var start = await _h.StartAsync();
        return (start.InstanceId, await _h.OpenTaskAsync(start.InstanceId));
    }

    [Fact]
    public async Task ARoleLevelAsksTheDirectoryForTheRoleInTheRequestUnitAndKeepsOnlyEligibleHolders()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob };
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob, Dave };   // Dave holds the role but not TASK_ACT
        var (_, task) = await StartWithAsync(RoleLevel("L1", "APPROVER"));
        Assert.Equal(ApprovalTaskStatus.Pending, task.Status);
        Assert.Equal(new[] { Bob }, await _h.CandidatesAsync(task.Id));
        Assert.True(_h.Directory.RoleInUnitCalls > 0);
    }

    [Fact]
    public async Task ARoleLevelWithNobodyEligibleNeedsAnAssignmentAndSaysWhy()
    {
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Dave };
        var (_, task) = await StartWithAsync(RoleLevel("L1", "APPROVER"));
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
        Assert.False(string.IsNullOrEmpty(task.NeedsAssignmentReason));
    }

    [Fact]
    public async Task SeveralEligibleHoldersOfAnAssignedSingleLevelAreAmbiguousUntilSomeoneAssigns()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob, Carol };
        var (_, task) = await StartWithAsync(RoleLevel("L1", "APPROVER"));
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
    }

    [Fact]
    public async Task ACandidatePoolNotifiesAndAllowsEveryoneInIt()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob, Carol };
        var (_, task) = await StartWithAsync(RoleLevel("L1", "APPROVER", ApprovalSelectionPolicy.CandidatePoolAnyOne));
        Assert.Equal(ApprovalTaskStatus.Pending, task.Status);
        Assert.Equal(new[] { Bob, Carol }.OrderBy(i => i), (await _h.CandidatesAsync(task.Id)).OrderBy(i => i));
        Assert.Equal(new[] { Bob, Carol }.OrderBy(i => i), _h.Notices.AllRecipients.Where(r => r == Bob || r == Carol).OrderBy(i => i));
    }

    [Fact]
    public async Task APoolLargerThanItsCapIsNotCreated()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob, Carol };
        var (_, task) = await StartWithAsync(RoleLevel("L1", "APPROVER", ApprovalSelectionPolicy.CandidatePoolAnyOne, poolCap: 1));
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
    }

    [Fact]
    public async Task ARoleLevelOverSeveralUnitsNeedsSomeoneEligibleInAllOfThem()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.ActHolders[OtherCenter] = new List<Guid> { Carol };
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob, Carol };
        _h.Directory.RoleHolders[("APPROVER", OtherCenter)] = new List<Guid> { Bob, Carol };
        var (_, task) = await StartWithAsync(RoleLevel("L1", "APPROVER"), Center, OtherCenter);
        Assert.Equal(ApprovalTaskStatus.Pending, task.Status);
        Assert.Equal(new[] { Carol }, await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task TheNearestUnitResolverWalksUpOnlyAndSkipsTenantWideHolders()
    {
        _h.Directory.TenantActHolders.Add(Dave);
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob };
        var (_, task) = await StartWithAsync(ResolverLevel("L1"), Room);
        Assert.Equal(new[] { Bob }, await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task TheNearestUnitResolverNeverWidensToTheWholeTenant()
    {
        _h.Directory.TenantActHolders.Add(Dave);
        var (_, task) = await StartWithAsync(ResolverLevel("L1"), OtherCenter);
        Assert.Equal(ApprovalTaskStatus.NeedsAssignment, task.Status);
    }

    [Fact]
    public async Task AFailingRoleLookupFailsTheRequestInsteadOfAssigningNobody()
    {
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid> { Bob };
        _h.Directory.RoleInUnitUnavailable = true;
        _h.InvolvedUnits.Clear();
        _h.InvolvedUnits.Add(Center);
        await _h.PublishAsync(new[] { RoleLevel("L1", "APPROVER") });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        await Assert.ThrowsAsync<UserDirectoryUnavailableException>(() => _h.StartAsync());
    }

    [Fact]
    public async Task ASpecificUserLevelMayNameAnAdministratorButARoleLevelNeverGetsOne()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob };
        var (_, task) = await StartWithAsync(SpecificLevel("L1", Admin));
        Assert.Equal(new[] { Admin }, await _h.CandidatesAsync(task.Id));
    }

    [Fact]
    public async Task TheDirectoryDefaultForRolesInAUnitFailsClosed()
    {
        IUserDirectory plain = new PlainDirectory();
        await Assert.ThrowsAsync<UserDirectoryUnavailableException>(() => plain.GetByRolesInUnitAsync("t", new[] { "R" }, Guid.NewGuid()));
    }

    private sealed class PlainDirectory : IUserDirectory
    {
        public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default) => Task.FromResult<DirectoryUser?>(null);

        public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DirectoryUser>>(Array.Empty<DirectoryUser>());

        public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => GetAllAsync(tenantId, cancellationToken);

        public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DirectoryRole>>(Array.Empty<DirectoryRole>());

        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) => GetAllAsync(tenantId, cancellationToken);

        public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) => GetAllAsync(tenantId, cancellationToken);
    }
}
