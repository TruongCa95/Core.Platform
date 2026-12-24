using BuildingBlocks.Authorization.Enforcement;
using Domain.Enums;
using Modules.Approval.Application.Queries.GetApprovalInstance;
using Modules.Approval.Application.Queries.GetListApprovalMonitor;
using Modules.Approval.Application.Queries.GetListApprovalAssignee;
using Modules.Approval.Application.Queries.GetListMyApprovalTask;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalQueryTests
{
    private readonly ApprovalHarness _h = new();

    public ApprovalQueryTests()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.ActHolders[OtherCenter] = new List<Guid> { Bob };
    }

    private async Task<Guid> StartAsync(params Guid[] units)
    {
        _h.InvolvedUnits.Clear();
        _h.InvolvedUnits.AddRange(units.Length == 0 ? new[] { Center } : units);
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob), SpecificLevel("L2", Carol) });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        return (await _h.StartAsync()).InstanceId;
    }

    private async Task<Modules.Approval.Application.Queries.GetListMyApprovalTask.GetListMyApprovalTaskQueryResult[]> MineAsync(Guid user, UnitScope scope)
    {
        _h.Current.UserId = user;
        using var s = _h.Scope();
        var page = await s.Create<GetListMyApprovalTaskQueryHandler>().Handle(new GetListMyApprovalTaskQuery { Scope = scope }, default);
        return page.Items.ToArray();
    }

    [Fact]
    public async Task MyTasksShowOnlyOpenTasksOfTheCurrentCandidate()
    {
        await StartAsync();
        Assert.Single(await MineAsync(Bob, UnitScope.All));
        Assert.Empty(await MineAsync(Carol, UnitScope.All));
        Assert.Empty(await MineAsync(Dave, UnitScope.All));
    }

    [Fact]
    public async Task MyTasksAreLimitedToTheScopeOfEveryUnitOfTheRequest()
    {
        await StartAsync(Center, OtherCenter);
        Assert.Single(await MineAsync(Bob, UnitScope.All));
        Assert.Empty(await MineAsync(Bob, UnitScope.Of(new[] { Center })));
        Assert.Single(await MineAsync(Bob, UnitScope.Of(new[] { Center, OtherCenter })));
        Assert.Empty(await MineAsync(Bob, UnitScope.None));
    }

    [Fact]
    public async Task TheDetailIsHiddenFromPeopleWhoAreNotPartiesAndOutOfScope()
    {
        var id = await StartAsync();
        _h.Current.UserId = Dave;
        _h.Permissions.Granted.Remove(Modules.Approval.Authorization.ApprovalAuthorizationCatalog.TaskManage);
        using var s = _h.Scope();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => s.Create<GetApprovalInstanceQueryHandler>().Handle(new GetApprovalInstanceQuery { InstanceId = id, Scope = UnitScope.All }, default));

        _h.Current.UserId = Bob;
        using var out_ = _h.Scope();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => out_.Create<GetApprovalInstanceQueryHandler>().Handle(new GetApprovalInstanceQuery { InstanceId = id, Scope = UnitScope.Of(new[] { OtherCenter }) }, default));
    }

    [Fact]
    public async Task ACandidateSeesTheDetailWithTheirTaskAndNoMoney()
    {
        var id = await StartAsync();
        _h.Current.UserId = Bob;
        using var s = _h.Scope();
        var detail = await s.Create<GetApprovalInstanceQueryHandler>().Handle(new GetApprovalInstanceQuery { InstanceId = id, Scope = UnitScope.All }, default);
        Assert.NotNull(detail.MyTaskId);
        Assert.Single(detail.Levels);   // tasks exist only for the levels reached so far
        Assert.Equal("/test", detail.BusinessRoute);
        Assert.Equal(3, detail.Counts["sessions"]);
        Assert.Contains(detail.Levels[0].Candidates, c => c.UserId == Bob);
    }

    [Fact]
    public async Task TheMonitorSeesEveryRequestInScopeAndTheManagerPickerExcludesTheSubmitter()
    {
        var id = await StartAsync();
        _h.Current.UserId = Manager;
        using (var s = _h.Scope())
        {
            var page = await s.Create<GetListApprovalMonitorQueryHandler>().Handle(new GetListApprovalMonitorQuery { Scope = UnitScope.All }, default);
            Assert.Single(page.Items);
            var none = await s.Create<GetListApprovalMonitorQueryHandler>().Handle(new GetListApprovalMonitorQuery { Scope = UnitScope.Of(new[] { OtherCenter }) }, default);
            Assert.Empty(none.Items);
        }
        using (var s = _h.Scope())
        {
            var assignees = await s.Create<GetListApprovalAssigneeQueryHandler>().Handle(new GetListApprovalAssigneeQuery { InstanceId = id }, default);
            Assert.Equal(new[] { Bob, Carol }.OrderBy(i => i), assignees.Select(a => a.Id).OrderBy(i => i));
            Assert.DoesNotContain(Admin, assignees.Select(a => a.Id));
        }
    }
}
