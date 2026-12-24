using Microsoft.EntityFrameworkCore;
using Infrastructure.Database;
using Xunit;

namespace TimeSheetManagement.Tests.Approval;

public class ApprovalArchitectureTests
{
    [Fact]
    public void TheApprovalModuleReferencesNoOtherModule()
    {
        var assembly = typeof(Modules.Approval.Infrastructure.ApprovalModule).Assembly;
        var referenced = assembly.GetReferencedAssemblies().Select(a => a.Name).Where(n => n != null).ToList();
        var modules = new[] { "Classroom", "Student", "Timesheet", "Payroll", "Organization", "WorkSchedule", "Audit", "Notification" };
        Assert.Empty(referenced.Intersect(modules));
    }

    [Fact]
    public void ApprovalActionsAreAppendOnly()
    {
        // The history of a request: the engine only adds rows; nothing updates or deletes one.
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "Modules", "Approval"))) root = root.Parent;
        Assert.NotNull(root);
        var calls = Directory.EnumerateFiles(Path.Combine(root!.FullName, "Modules", "Approval"), "*.cs", SearchOption.AllDirectories)
            .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"ApprovalActions\.(\w+)").Select(m => m.Groups[1].Value)).Distinct().ToList();
        Assert.NotEmpty(calls);
        Assert.All(calls, c => Assert.Contains(c, new[] { "AddAsync", "AddRangeAsync", "GetAll" }));
    }

    [Fact]
    public async Task EveryApprovalTableIsPartOfTheModel()
    {
        var options = new DbContextOptionsBuilder<MySqlDBContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new MySqlDBContext(options, new Tenant());
        var names = context.Model.GetEntityTypes().Select(e => e.GetTableName()).Where(n => n != null && n.StartsWith("Approval")).ToList();
        Assert.Equal(10, names.Count);
    }

    private sealed class Tenant : BuildingBlocks.Models.ITenantContext
    {
        public string? TenantId { get; set; } = "t";
    }
}
