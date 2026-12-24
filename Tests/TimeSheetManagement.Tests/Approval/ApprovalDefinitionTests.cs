using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Commands.CopyApprovalVersion;
using Modules.Approval.Application.Commands.PublishApprovalVersion;
using Modules.Approval.Application.Commands.RetireApprovalVersion;
using Modules.Approval.Application.Commands.SaveApprovalDraft;
using Xunit;
using static TimeSheetManagement.Tests.Approval.ApprovalHarness;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalDefinitionTests
{
    private readonly ApprovalHarness _h = new();

    public ApprovalDefinitionTests()
    {
        _h.Directory.ActHolders[Center] = new List<Guid> { Bob, Carol };
    }

    [Fact]
    public async Task PublishMakesTheVersionTheOnlyPublishedOne()
    {
        var (definition, v1) = await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        using (var s = _h.Scope())
        {
            var copy = await s.Create<CopyApprovalVersionCommandHandler>().Handle(new CopyApprovalVersionCommand { DefinitionId = definition, FromVersionId = v1 }, default);
            Assert.Equal(2, copy.VersionNo);
            var published = await s.Create<PublishApprovalVersionCommandHandler>().Handle(new PublishApprovalVersionCommand
                { DefinitionId = definition, VersionId = copy.VersionId, ExpectedVersion = copy.VersionToken, AcknowledgeWarnings = true }, default);
            Assert.Equal(copy.VersionId, published.VersionId);
        }
        using var check = _h.Scope();
        var versions = await check.UnitOfWork.ApprovalDefinitionVersions.GetAll().Where(v => v.DefinitionId == definition).OrderBy(v => v.VersionNo).ToListAsync();
        Assert.Equal(new[] { ApprovalVersionStatus.Retired, ApprovalVersionStatus.Published }, versions.Select(v => v.Status));
        var def = await check.UnitOfWork.ApprovalDefinitions.GetAll().FirstAsync(d => d.Id == definition);
        Assert.Equal(versions[1].Id, def.PublishedVersionId);
    }

    [Fact]
    public async Task APublishedVersionCannotBeEdited()
    {
        var (definition, version) = await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        using var s = _h.Scope();
        var current = await s.UnitOfWork.ApprovalDefinitionVersions.GetAll().FirstAsync(v => v.Id == version);
        await Assert.ThrowsAnyAsync<Exception>(() => s.Create<SaveApprovalDraftCommandHandler>().Handle(new SaveApprovalDraftCommand
            { DefinitionId = definition, VersionId = version, ExpectedVersion = current.Version, Levels = new() { SpecificLevel("X", Bob) } }, default));
    }

    [Fact]
    public async Task CopyKeepsTheStepKeysOfTheLevels()
    {
        var (definition, version) = await _h.PublishAsync(new[] { SpecificLevel("L1", Bob), SpecificLevel("L2", Carol) });
        using var s = _h.Scope();
        var copy = await s.Create<CopyApprovalVersionCommandHandler>().Handle(new CopyApprovalVersionCommand { DefinitionId = definition, FromVersionId = version }, default);
        var from = await s.UnitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == version).OrderBy(l => l.Order).Select(l => l.StepKey).ToListAsync();
        var to = await s.UnitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == copy.VersionId).OrderBy(l => l.Order).Select(l => l.StepKey).ToListAsync();
        Assert.Equal(from, to);
    }

    [Fact]
    public async Task ASavedDraftWithAStaleTokenIsAConflict()
    {
        var (definition, version) = await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        Guid draft;
        int token;
        using (var s = _h.Scope())
        {
            var copy = await s.Create<CopyApprovalVersionCommandHandler>().Handle(new CopyApprovalVersionCommand { DefinitionId = definition, FromVersionId = version }, default);
            draft = copy.VersionId;
            token = copy.VersionToken;
        }
        using (var s = _h.Scope())
        {
            await s.Create<SaveApprovalDraftCommandHandler>().Handle(new SaveApprovalDraftCommand
                { DefinitionId = definition, VersionId = draft, ExpectedVersion = token, Levels = new() { SpecificLevel("L1b", Bob) } }, default);
        }
        using var stale = _h.Scope();
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => stale.Create<SaveApprovalDraftCommandHandler>().Handle(new SaveApprovalDraftCommand
            { DefinitionId = definition, VersionId = draft, ExpectedVersion = token, Levels = new() { SpecificLevel("L1c", Bob) } }, default));
    }

    [Fact]
    public async Task PublishRefusesALevelWhoseUserCannotApprove()
    {
        var level = SpecificLevel("L1", Dave);
        level.ScopePolicy = ApprovalScopePolicy.SpecificUnit;
        level.ScopeOrgUnitId = Center;
        await Assert.ThrowsAnyAsync<Exception>(() => _h.PublishAsync(new[] { level }));
    }

    [Fact]
    public async Task PublishRefusesADraftWithoutLevels()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => _h.PublishAsync(Array.Empty<Modules.Approval.Application.Services.ApprovalLevelDto>()));
    }

    [Fact]
    public async Task RetiringThePublishedVersionLeavesNoBinding()
    {
        var (definition, version) = await _h.PublishAsync(new[] { SpecificLevel("L1", Bob) });
        using (var s = _h.Scope())
        {
            var current = await s.UnitOfWork.ApprovalDefinitionVersions.GetAll().FirstAsync(v => v.Id == version);
            await s.Create<RetireApprovalVersionCommandHandler>().Handle(new RetireApprovalVersionCommand { DefinitionId = definition, VersionId = version, ExpectedVersion = current.Version }, default);
        }
        using var check = _h.Scope();
        var def = await check.UnitOfWork.ApprovalDefinitions.GetAll().FirstAsync(d => d.Id == definition);
        Assert.Null(def.PublishedVersionId);
    }
}
