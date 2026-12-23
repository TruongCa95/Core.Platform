using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Audit.Authorization;

namespace Modules.Audit.Application.Queries.GetAuditModules
{
    /// <summary>The module codes that have lines in the caller's scope, so the screen can filter by them. Taken from the data, not from a fixed list.</summary>
    public sealed class GetAuditModulesQuery : IRequest<IReadOnlyList<string>>, IUnitScopedRequest
    {
        [JsonIgnore]
        public string ScopePermission => AuditAuthorizationCatalog.View;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
