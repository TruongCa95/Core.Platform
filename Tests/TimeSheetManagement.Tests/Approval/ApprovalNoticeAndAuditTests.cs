using Domain.Enums;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalNoticeAndAuditTests
{
    private readonly ApprovalHarness _h = new();

    public ApprovalNoticeAndAuditTests()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
        _h.Directory.ManageHolders.Add(Manager);
    }

    private async Task<Guid> StartAsync()
    {
        await _h.PublishAsync(new[] { SpecificLevel("L1", Bob), SpecificLevel("L2", Carol) });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        return (await _h.StartAsync()).InstanceId;
    }

    [Fact]
    public async Task OnlyTheExactCandidateIsNotifiedInTheAppWithoutEmailAndWithATargetPage()
    {
        await StartAsync();
        var sent = _h.Notices.Sent.Where(s => s.Recipients.Contains(Bob)).ToList();
        Assert.Single(sent);
        Assert.Equal(new[] { Bob }, sent[0].Recipients);
        Assert.False(sent[0].Message.SendEmail);
        Assert.False(string.IsNullOrEmpty(sent[0].Message.TargetRoute));
        Assert.DoesNotContain(Carol, _h.Notices.AllRecipients);
        Assert.DoesNotContain(Admin, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task EveryNoticeIsInAppOnly()
    {
        var id = await StartAsync();
        await _h.ApproveAsync((await _h.OpenTaskAsync(id)).Id, Bob);
        await _h.ApproveAsync((await _h.OpenTaskAsync(id)).Id, Carol, "k2");
        Assert.NotEmpty(_h.Notices.Sent);
        Assert.All(_h.Notices.Sent, s => Assert.False(s.Message.SendEmail));
    }

    [Fact]
    public async Task TheNextApproverIsNotifiedWhenTheFirstLevelApproves()
    {
        var id = await StartAsync();
        await _h.ApproveAsync((await _h.OpenTaskAsync(id)).Id, Bob);
        Assert.Contains(Carol, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task TheSubjectIsToldWhenTheRequestIsRejected()
    {
        var id = await StartAsync();
        await _h.RejectAsync((await _h.OpenTaskAsync(id)).Id, Bob, "wrong");
        Assert.Contains(Subject, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task TheManagersAreToldWhenALevelHasNobodyToApprove()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Carol };
        _h.Directory.RoleHolders[("APPROVER", Center)] = new List<Guid>();
        await _h.PublishAsync(new[] { RoleLevel("L1", "APPROVER") });
        await _h.SetModeAsync(ApprovalMode.Enforce);
        await _h.StartAsync();
        Assert.Contains(Manager, _h.Notices.AllRecipients);
    }

    [Fact]
    public async Task EveryStepIsAuditedWithoutMoneyAndSecretsAndTheApprovalAuditNamesTheInstance()
    {
        var id = await StartAsync();
        await _h.ApproveAsync((await _h.OpenTaskAsync(id)).Id, Bob);
        await _h.RejectAsync((await _h.OpenTaskAsync(id)).Id, Carol, "wrong");
        var actions = _h.Audit.Records.Where(r => r.EntityType == Modules.Approval.Application.Services.ApprovalAuditActions.EntityInstance).Select(r => r.Action).ToList();
        Assert.Contains("Submitted", actions);
        Assert.Contains("Approved", actions);
        Assert.Contains("Rejected", actions);
        Assert.All(_h.Audit.Records, r =>
        {
            Assert.Equal("APPROVAL", r.Module);
            Assert.True(r.Summary.Length <= 500);
            Assert.DoesNotContain("VND", r.Summary + r.After + r.Before, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task DefinitionAndSettingChangesAreAudited()
    {
        await StartAsync();
        var actions = _h.Audit.Records.Select(r => r.Action).ToList();
        Assert.Contains("DefinitionCreated", actions);
        Assert.Contains("DraftSaved", actions);
        Assert.Contains("VersionPublished", actions);
        Assert.Contains("ModeChanged", actions);
    }
}
