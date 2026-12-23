using MediatR;

namespace Modules.Timesheet.Application.Commands.DeleteTimesheet
{
    public class DeleteTimesheetByIdCommand : IRequest<bool>, BuildingBlocks.Authorization.Enforcement.IUnitScopedRequest
    {
        /// <summary>Where the caller may use the write permission (set by the pipeline; HR extension).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string ScopePermission => Modules.Timesheet.Authorization.TimesheetAuthorizationCatalog.Delete;

        [System.Text.Json.Serialization.JsonIgnore]
        public BuildingBlocks.Authorization.Enforcement.UnitScope Scope { get; set; } = BuildingBlocks.Authorization.Enforcement.UnitScope.None;

        public Guid Id { get; set; }
    }
}
