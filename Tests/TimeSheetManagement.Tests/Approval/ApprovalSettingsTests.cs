using System.Data;
using Domain.Enums;
using Modules.Approval.Application.Commands.SetApprovalProcessMode;
using Modules.Approval.Application.Services;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalSettingsTests
{
    private readonly ApprovalHarness _h = new();

    public ApprovalSettingsTests()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob };
    }

    [Fact]
    public async Task ByDefaultEverythingIsOffAndNothingStarts()
    {
        using var s = _h.Scope();
        Assert.Equal(ApprovalMode.Off, await s.Requests.GetModeAsync(Process, new[] { Center }, 2026, 12));
        Assert.False(await s.Requests.IsEnabledAsync(Process, new[] { Center }, 2026, 12));
        await Assert.ThrowsAsync<DuplicateNameException>(() => s.Requests.StartAsync(_h.Submit(), "k"));
    }

    [Fact]
    public async Task AnUnregisteredProcessIsAlwaysOffAndCannotBeEnabled()
    {
        using (var s = _h.Scope())
        {
            Assert.Equal(ApprovalMode.Off, await s.Requests.GetModeAsync("UNKNOWN", new[] { Center }, 2026, 12));
            await Assert.ThrowsAnyAsync<Exception>(() => s.Create<SetApprovalProcessModeCommandHandler>().Handle(
                new SetApprovalProcessModeCommand { ProcessType = "UNKNOWN", Mode = ApprovalMode.Enforce }, default));
        }
    }

    [Fact]
    public async Task EnforceNeedsAPublishedDefinition()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => _h.SetModeAsync(ApprovalMode.Enforce));
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        using var s = _h.Scope();
        Assert.True(await s.Requests.IsEnabledAsync(Process, new[] { Center }, 2026, 12));
    }

    [Fact]
    public async Task ShadowDoesNotRunTheEngine()
    {
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        await _h.SetModeAsync(ApprovalMode.Shadow);
        using var s = _h.Scope();
        Assert.Equal(ApprovalMode.Shadow, await s.Requests.GetModeAsync(Process, new[] { Center }, 2026, 12));
        Assert.False(await s.Requests.IsEnabledAsync(Process, new[] { Center }, 2026, 12));
    }

    [Fact]
    public async Task AUnitSettingOverridesTheTenantAndTheLeastEnabledUnitWins()
    {
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        await _h.SetModeAsync(ApprovalMode.Off, Room);
        using var s = _h.Scope();
        Assert.Equal(ApprovalMode.Enforce, await s.Requests.GetModeAsync(Process, new[] { Center }, 2026, 12));
        Assert.Equal(ApprovalMode.Off, await s.Requests.GetModeAsync(Process, new[] { Room }, 2026, 12));
        Assert.Equal(ApprovalMode.Off, await s.Requests.GetModeAsync(Process, new[] { Center, Room }, 2026, 12));
    }

    [Fact]
    public async Task TheMonthWindowLimitsTheSetting()
    {
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        using (var s = _h.Scope())
        {
            await s.Create<SetApprovalProcessModeCommandHandler>().Handle(new SetApprovalProcessModeCommand
                { ProcessType = Process, Mode = ApprovalMode.Enforce, EnabledFromYear = 2027, EnabledFromMonth = 1 }, default);
        }
        using var check = _h.Scope();
        Assert.Equal(ApprovalMode.Off, await check.Requests.GetModeAsync(Process, new[] { Center }, 2026, 12));
        Assert.Equal(ApprovalMode.Enforce, await check.Requests.GetModeAsync(Process, new[] { Center }, 2027, 1));
    }

    [Fact]
    public async Task ChangingASettingWithAStaleVersionIsAConflict()
    {
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        Guid id;
        using (var s = _h.Scope())
        {
            var first = await s.Create<SetApprovalProcessModeCommandHandler>().Handle(new SetApprovalProcessModeCommand { ProcessType = Process, Mode = ApprovalMode.Shadow }, default);
            id = first.Id;
        }
        using (var s = _h.Scope())
        {
            await s.Create<SetApprovalProcessModeCommandHandler>().Handle(new SetApprovalProcessModeCommand { ProcessType = Process, Mode = ApprovalMode.Enforce, EnabledFromYear = 2026, EnabledFromMonth = 1, ExpectedVersion = 1 }, default);
        }
        using var stale = _h.Scope();
        await Assert.ThrowsAsync<DuplicateNameException>(() => stale.Create<SetApprovalProcessModeCommandHandler>().Handle(
            new SetApprovalProcessModeCommand { ProcessType = Process, Mode = ApprovalMode.Off, ExpectedVersion = 1 }, default));
        Assert.NotEqual(Guid.Empty, id);
    }
}
