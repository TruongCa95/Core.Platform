using BuildingBlocks.Identity;
using BuildingBlocks.Models;

namespace Modules.Organization.Application.Services
{
    /// <summary>
    /// The units that lie on one branch of the tenant's unit tree with a given unit: the unit itself, every unit above it
    /// and every unit below it. Used to refuse the same position twice for a person at a center and at a unit of that center.
    /// </summary>
    public sealed class OrgUnitBranch
    {
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public OrgUnitBranch(IUserDirectory directory, ITenantContext tenant)
        {
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<IReadOnlySet<Guid>> OfAsync(Guid unitId, CancellationToken cancellationToken)
        {
            var branch = new HashSet<Guid> { unitId };
            if (string.IsNullOrWhiteSpace(_tenant.TenantId)) return branch;

            var units = (await _directory.GetOrgUnitsAsync(_tenant.TenantId, cancellationToken)).ToDictionary(u => u.Id);
            // Up: the parents, with a guard against a cycle in bad data.
            for (var current = unitId; units.TryGetValue(current, out var unit) && unit.ParentId is { } parent && branch.Add(parent);)
                current = parent;

            // Down: breadth first over the children.
            var children = units.Values.Where(u => u.ParentId.HasValue).ToLookup(u => u.ParentId!.Value, u => u.Id);
            var queue = new Queue<Guid>();
            queue.Enqueue(unitId);
            while (queue.Count > 0)
                foreach (var child in children[queue.Dequeue()])
                    if (branch.Add(child)) queue.Enqueue(child);
            return branch;
        }
    }
}
