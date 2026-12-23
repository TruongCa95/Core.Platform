using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using MediatR;
using Modules.Audit.Authorization;

namespace Modules.Audit.Application.Queries.GetAuditEntries
{
    /// <summary>
    /// The change log, newest first, for the units in the caller's scope (a line of no unit only for a tenant-wide caller).
    /// <see cref="From"/> and <see cref="To"/> are Vietnam days, both included.
    /// </summary>
    public sealed class GetAuditEntriesQuery : IRequest<PagedResult<AuditEntryResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? Module { get; set; }

        public string? EntityType { get; set; }

        public string? EntityKey { get; set; }

        public Guid? ActorUserId { get; set; }

        public Guid? EmployeeId { get; set; }

        public Guid? OrgUnitId { get; set; }

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }

        [JsonIgnore]
        public string ScopePermission => AuditAuthorizationCatalog.View;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
