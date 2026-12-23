using BuildingBlocks.Authorization.Enforcement;
using Modules.Timesheet.Application.Queries.GetListTimesheet;
using Modules.Timesheet.Authorization;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>Who sees whose timesheets: only one's own, unless the matrix grants TIMESHEET.VIEW_ALL.</summary>
public class TimesheetViewScopeTests
{
    [Fact]
    public void ViewAllIsAnOrdinaryActionOfTheTimesheetModule()
    {
        var permission = Assert.Single(new TimesheetAuthorizationCatalog().Permissions, p => p.Code == "TIMESHEET.VIEW_ALL");
        Assert.False(permission.IsHighRisk);
        Assert.Equal(TimesheetAuthorizationCatalog.ViewAll, permission.Code);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void FullAccessFollowsViewAllOnly(bool viewAll, bool expected)
    {
        var query = new GetListTimesheetQuery { ViewAllScope = viewAll ? UnitScope.All : UnitScope.None, SelectedTeacherId = Guid.NewGuid() };
        Assert.Equal(expected, query.IsFullAccess);
    }

    [Fact]
    public async Task WithoutViewAllAndWithoutAUserIdNothingIsReturned()
    {
        // The handler must stop before querying: no unit of work is needed (null would throw if it were used).
        var handler = new GetListTimesheetQueryHandler(null!, null!, null!, null!, null!);
        var result = await handler.Handle(
            new GetListTimesheetQuery { ViewAllScope = UnitScope.None, Scope = UnitScope.All, CurrentUserId = null, SelectedTeacherId = Guid.NewGuid() },
            CancellationToken.None);

        Assert.Empty(result.Results);
        Assert.Equal(0, result.TotalCount);
    }
}
