using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkUnitFilter : IWorkUnitFilter
    {
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public WorkUnitFilter(IUserDirectory directory, ITenantContext tenant)
        {
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<UnitScope> NarrowAsync(UnitScope scope, Guid? orgUnitId, CancellationToken cancellationToken = default)
        {
            if (orgUnitId is not { } unit || scope.IsNone) return scope;
            var units = string.IsNullOrWhiteSpace(_tenant.TenantId)
                ? Array.Empty<DirectoryOrgUnit>()
                : await _directory.GetOrgUnitsAsync(_tenant.TenantId, cancellationToken);
            var children = units.Where(u => u.ParentId.HasValue).ToLookup(u => u.ParentId!.Value, u => u.Id);
            var inside = new HashSet<Guid> { unit };
            var stack = new Stack<Guid>(inside);
            while (stack.Count > 0)
                foreach (var child in children[stack.Pop()])
                    if (inside.Add(child)) stack.Push(child);
            return scope.IsAll ? UnitScope.Of(inside) : UnitScope.Of(scope.Units.Where(inside.Contains));
        }
    }
}
