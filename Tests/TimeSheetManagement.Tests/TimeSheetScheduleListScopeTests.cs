using BuildingBlocks.Authorization.Enforcement;
using Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule;
using Modules.Timesheet.Authorization;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>
    /// The schedule list is unit-scoped: the pipeline sets its scope from TIMESHEET.SCHEDULE_VIEW and the handler keeps
    /// only that scope's classes. (The handler runs EF queries, covered by the MySQL tests; here the contract.)
    /// </summary>
    public class TimeSheetScheduleListScopeTests
    {
        [Fact]
        public void TheListIsScopedBySchedulePermissionAndFailsClosedUntilTheScopeIsSet()
        {
            var query = new GetListTimeSheetScheduleQuery();
            Assert.IsAssignableFrom<IUnitScopedRequest>(query);
            Assert.Equal(TimesheetAuthorizationCatalog.ScheduleView, query.ScopePermission);
            Assert.True(query.Scope.IsNone);
        }
    }
}
