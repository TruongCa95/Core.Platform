using BuildingBlocks.Authorization.Enforcement;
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

    private async Task<Guid> SaveAsync(SaveAssignmentCommand command)
    {
        using var context = new MySqlDBContext(_options, _tenant);
        command.Scope = UnitScope.All;
        return await new SaveAssignmentCommandHandler(NewUnitOfWork(context)).Handle(command, CancellationToken.None);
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
    public async Task AnAssignmentCanBeMovedToAnotherUnit()
    {
        var (employee, position) = await SeedAsync();
        var id = await SaveAsync(new SaveAssignmentCommand { EmployeeId = employee, OrgUnitId = Unit, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });
        var other = Guid.NewGuid();

        await SaveAsync(new SaveAssignmentCommand { Id = id, EmployeeId = employee, OrgUnitId = other, PositionId = position, EffectiveFrom = new DateTime(2026, 1, 1) });

        Assert.Equal(other, Stored(id).OrgUnitId);
    }
}
