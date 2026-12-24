using BuildingBlocks.Audit;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.Audit;
using Modules.Audit.Application.Services;
using Modules.Organization.Application.Services;
using BuildingBlocks.Models;
using Domain.Entities.Organization;
using Domain.Entities.TimeSheet;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Commands.SaveAssignment;
using Xunit;

namespace TimeSheetManagement.Tests.Organization;

/// <summary>
/// Runs the handler on the real unit of work (EF in memory), because the in-memory test doubles keep the same objects
/// and cannot tell a change that EF tracks from one it silently drops.
/// </summary>
public class SaveAssignmentTests
{
    private static readonly Guid Unit = Guid.NewGuid();
    private readonly DbContextOptions<MySqlDBContext> _options = new DbContextOptionsBuilder<MySqlDBContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
    private readonly Tenant _tenant = new();

    private sealed class Tenant : ITenantContext
    {
        public string? TenantId { get; set; } = "tenant-a";
    }

    private UnitOfWork NewUnitOfWork(MySqlDBContext context) => new(
        context,
        new Repository<TimeSheet>(context), new Repository<ClassRoom>(context), new Repository<ClassRoomTimeSheet>(context),
        new Repository<Students>(context), new Repository<Salary>(context), new Repository<TimesheetReview>(context),
        new Repository<StudentClasses>(context));

    private async Task<(Guid Employee, Guid Position)> SeedAsync()
    {
        using var context = new MySqlDBContext(_options, _tenant);
        var employee = new Employee { Code = "NV1", FullName = "An" };
        var position = new Position { Code = "GV", Name = "Giáo viên" };
        context.AddRange(employee, position);
        await context.SaveChangesAsync();
        return (employee.Id, position.Id);
    }

    private readonly AuditNoticeQueue _queue = new();

    private sealed class CurrentUserStub : ICurrentUserService
    {
        public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CurrentUser(Guid.NewGuid(), "manager", "tenant-a", "m@x"));
    }

    private OrganizationAuditLog LogFor(UnitOfWork unitOfWork) => new(new AuditTrail(unitOfWork, new CurrentUserStub(), _queue));

    private async Task<Guid> SaveAsync(SaveAssignmentCommand command)
    {
        using var context = new MySqlDBContext(_options, _tenant);
        command.Scope = UnitScope.All;
        var unitOfWork = NewUnitOfWork(context);
        return await new SaveAssignmentCommandHandler(unitOfWork, LogFor(unitOfWork), new OrgUnitBranch(new UnitTree(), _tenant))
            .Handle(command, CancellationToken.None);
    }

    private static readonly Guid Center = Guid.NewGuid();
    private static readonly Guid Room = Guid.NewGuid();
    private static readonly Guid OtherCenter = Guid.NewGuid();

    /// <summary>Center has one sub-unit (Room); OtherCenter stands apart. The tests' own <c>Unit</c> is not in the tree.</summary>
    private sealed class UnitTree : IUserDirectory
    {
        public Task<IReadOnlyList<DirectoryOrgUnit>> GetOrgUnitsAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryOrgUnit>>(new[]
            {
                new DirectoryOrgUnit(Center, "C", "Center", true), new DirectoryOrgUnit(Room, "R", "Room", true, Center),
                new DirectoryOrgUnit(OtherCenter, "O", "Other", true)
            });

        public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task ThePositionCannotBeHeldAtACenterAndAtItsSubUnitAtOnce()
    {
        var (employee, position) = await SeedAsync();
        await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Center, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });

        // Below the center, and (the other way round) above a unit that already holds it.
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => SaveAsync(new SaveAssignmentCommand
            { EmployeeId = employee, OrgUnitId = Room, PositionId = position, EffectiveFrom = new DateTime(2026, 2, 1) }));
        var other = await SeedAsync();
        await SaveAsync(new SaveAssignmentCommand { EmployeeId = other.Employee, OrgUnitId = Room, PositionId = other.Position, EffectiveFrom = new DateTime(2026, 1, 1) });
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => SaveAsync(new SaveAssignmentCommand
            { EmployeeId = other.Employee, OrgUnitId = Center, PositionId = other.Position, EffectiveFrom = new DateTime(2026, 2, 1) }));
    }

    [Fact]
    public async Task ADifferentPositionOrAnotherCenterOrOtherDatesIsAllowed()
    {
        var (employee, position) = await SeedAsync();
        await SaveAsync(new SaveAssignmentCommand
            { EmployeeId = employee, OrgUnitId = Center, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1), EffectiveTo = new DateTime(2026, 3, 31) });

        await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = OtherCenter, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });
        await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Room, PositionId = position, EffectiveFrom = new DateTime(2026, 4, 1) });
    }

    private List<AuditEntry> Lines()
    {
        using var context = new MySqlDBContext(_options, _tenant);
        return context.Set<AuditEntry>().OrderBy(a => a.OccurredAtUtc).ToList();
    }

    [Fact]
    public async Task ACreatedAssignmentIsLoggedAndTheEmployeeIsToldOnTheEmployeesPage()
    {
        var (employee, position) = await SeedAsync();
        var id = await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });

        var line = Assert.Single(Lines());
        Assert.Equal("ORGANIZATION", line.Module);
        Assert.Equal(AuditActions.AssignmentCreated, line.Action);
        Assert.Equal(id.ToString(), line.EntityKey);
        Assert.Equal(Unit, line.OrgUnitId);
        Assert.Equal(employee, line.SubjectEmployeeId);
        var (told, notice) = Assert.Single(_queue.Pending);
        Assert.Equal(employee, told);
        Assert.Equal("/employees", notice.TargetRoute);
    }

    [Fact]
    public async Task SettingTheLastDayIsLoggedAsEndedWithBeforeAndAfter()
    {
        var (employee, position) = await SeedAsync();
        var id = await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });
        await SaveAsync(new SaveAssignmentCommand
        {
            Id = id, EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1), EffectiveTo = new DateTime(2026, 6, 30)
        });

        var ended = Lines().Last();
        Assert.Equal(AuditActions.AssignmentEnded, ended.Action);
        Assert.NotNull(ended.Before);
        Assert.Contains("30/06/2026", ended.After);
    }

    private EmployeeAssignment Stored(Guid id)
    {
        using var context = new MySqlDBContext(_options, _tenant);
        return context.Set<EmployeeAssignment>().Single(a => a.Id == id);
    }

    [Fact]
    public async Task AChangeToAnExistingAssignmentIsSaved()
    {
        var (employee, position) = await SeedAsync();
        var id = await SaveAsync(new SaveAssignmentCommand
        {
            EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1)
        });

        // The same request, a day later: the end date and the note must reach the database.
        var again = await SaveAsync(new SaveAssignmentCommand
        {
            Id = id, EmployeeId = employee, OrgUnitId = Unit, PositionId = position,
            EffectiveFrom = new DateTime(2026, 1, 1), EffectiveTo = new DateTime(2026, 6, 30), Note = "hết hạn"
        });

        Assert.Equal(id, again);
        var stored = Stored(id);
        Assert.Equal(new DateTime(2026, 6, 30), stored.EffectiveTo);
        Assert.Equal("hết hạn", stored.Note);
    }

    [Fact]
    public async Task TheSamePositionInTheSameUnitCannotOverlap()
    {
        var (employee, position) = await SeedAsync();
        await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });

        // Open-ended first row: any later start overlaps it, and so does a second open-ended row.
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => SaveAsync(new SaveAssignmentCommand
            { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 3, 1) }));
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => SaveAsync(new SaveAssignmentCommand
            { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2025, 1, 1), EffectiveTo = new DateTime(2026, 1, 1) }));
    }

    [Fact]
    public async Task AnAssignmentCanBeMovedToAnotherUnit()
    {
        var (employee, position) = await SeedAsync();
        var id = await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });
        var other = Guid.NewGuid();

        await SaveAsync(new SaveAssignmentCommand { Id = id, EmployeeId = employee, OrgUnitId = other, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });

        Assert.Equal(other, Stored(id).OrgUnitId);
    }
}
