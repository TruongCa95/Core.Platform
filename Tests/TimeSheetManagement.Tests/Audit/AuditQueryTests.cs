using BuildingBlocks.Authorization.Enforcement;
using Domain.Entities.Audit;
using Modules.Audit.Application.Queries.GetAuditEntries;
using Modules.Audit.Application.Queries.GetAuditModules;
using Modules.Audit.Application.Services;
using Modules.Organization.Contracts;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests.Audit;

/// <summary>Who may read which lines: a unit-scoped caller reads only the lines of their units; a line of no unit is for tenant-wide callers.</summary>
public class AuditQueryTests
{
    private static readonly Guid UnitA = Guid.NewGuid();
    private static readonly Guid UnitB = Guid.NewGuid();
    private readonly PayrollUnitOfWork _uow = new();

    public AuditQueryTests()
    {
        Add("WORK_SCHEDULE", UnitA, DateTime.UtcNow.AddMinutes(-3));
        Add("WORK_SCHEDULE", UnitB, DateTime.UtcNow.AddMinutes(-2));
        Add("ORGANIZATION", null, DateTime.UtcNow.AddMinutes(-1));
    }

    private void Add(string module, Guid? unit, DateTime at) =>
        _uow.AuditEntries.As().Items.Add(new AuditEntry { Module = module, EntityType = "x", Action = "a", Summary = "s", OrgUnitId = unit, OccurredAtUtc = at, TenantId = "tenant" });


    private async Task<IReadOnlyList<AuditEntryResult>> Read(UnitScope scope, string? module = null)
    {
        var handler = new GetAuditEntriesQueryHandler(_uow, new PassThrough(), new NoStaff());
        var page = await handler.Handle(new GetAuditEntriesQuery { Scope = scope, Module = module }, CancellationToken.None);
        return page.Items;
    }

    [Fact]
    public async Task ATenantWideCallerReadsEverythingNewestFirst()
    {
        var lines = await Read(UnitScope.All);

        Assert.Equal(3, lines.Count);
        Assert.Equal("ORGANIZATION", lines[0].Module);
    }

    [Fact]
    public async Task AUnitCallerReadsOnlyTheirUnitAndNeverALineOfNoUnit()
    {
        var lines = await Read(UnitScope.Of(new[] { UnitA }));

        Assert.Equal(UnitA, Assert.Single(lines).OrgUnitId);
    }

    [Fact]
    public async Task ACallerWithNoScopeReadsNothing() => Assert.Empty(await Read(UnitScope.None));

    [Fact]
    public async Task TheModuleFilterNarrowsTheLines()
    {
        Assert.Single(await Read(UnitScope.All, "ORGANIZATION"));
    }

    [Fact]
    public async Task TheModuleListComesFromTheDataWithinScope()
    {
        var handler = new GetAuditModulesQueryHandler(_uow);

        Assert.Equal(new[] { "ORGANIZATION", "WORK_SCHEDULE" }, await handler.Handle(new GetAuditModulesQuery { Scope = UnitScope.All }, CancellationToken.None));
        Assert.Equal(new[] { "WORK_SCHEDULE" }, await handler.Handle(new GetAuditModulesQuery { Scope = UnitScope.Of(new[] { UnitB }) }, CancellationToken.None));
    }

    private sealed class PassThrough : IAuditUnitFilter
    {
        public Task<UnitScope> NarrowAsync(UnitScope scope, Guid? orgUnitId, CancellationToken cancellationToken = default) => Task.FromResult(scope);
    }

    private sealed class NoStaff : IEmployeeAssignmentSource
    {
        public Task<IReadOnlyList<EmployeeSummary>> GetEmployeesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSummary>>(Array.Empty<EmployeeSummary>());
        public Task<EmployeeSummary?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<EmployeeSummary?>(null);
        public Task<IReadOnlyList<PositionSummary>> GetPositionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PositionSummary>>(Array.Empty<PositionSummary>());
        public Task<IReadOnlyList<AssignmentSummary>> GetAssignmentsAsync(IReadOnlyCollection<Guid> employeeIds, DateTime from, DateTime to,
            CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<AssignmentSummary>>(Array.Empty<AssignmentSummary>());
    }
}
