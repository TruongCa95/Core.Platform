using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    /// <summary>
    /// Timesheets by month, in one of three ways:
    /// <list type="bullet">
    /// <item>tenant-wide TIMESHEET.VIEW_ALL (and VIEW): everyone's, or the selected teacher's, with pay;</item>
    /// <item>VIEW_ALL held in some units only (HR extension), not asking for one's own: the sessions of those
    ///   units' classes, of every teacher or the selected one, without any amount (D1-5);</item>
    /// <item>otherwise: one's own sessions in every unit, with pay.</item>
    /// </list>
    /// </summary>
    public class GetListTimesheetQuery : UserContextQuery<PagedTimesheetResult>, IUnitScopedRequest
    {
        public string? Month { get; set; }

        public int? Year { get; set; }

        public Guid? SelectedTeacherId { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        /// <summary>Where the caller holds TIMESHEET.VIEW_ALL (set by the controller from the permission matrix).</summary>
        [JsonIgnore]
        public UnitScope ViewAllScope { get; set; } = UnitScope.None;

        /// <summary>Tenant-wide TIMESHEET.VIEW_ALL.</summary>
        public bool ViewAllTeachers => ViewAllScope.IsAll;

        /// <summary>Without TIMESHEET.VIEW_ALL a caller only ever sees their own timesheets, whatever teacherId says.</summary>
        public override bool IsFullAccess => ViewAllTeachers;

        [JsonIgnore]
        public string ScopePermission => TimesheetAuthorizationCatalog.View;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
