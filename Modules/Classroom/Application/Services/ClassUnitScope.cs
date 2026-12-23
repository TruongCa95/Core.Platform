using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Modules.Classroom.Contracts;
using Modules.Classroom.Application.Messages;

namespace Modules.Classroom.Application.Services
{
    public sealed class ClassUnitScope : IClassUnitScope
    {
        private readonly IClassroomQueries _classrooms;

        public ClassUnitScope(IClassroomQueries classrooms) => _classrooms = classrooms;

        public async Task EnsureInScopeAsync(UnitScope scope, IEnumerable<Guid> classIds, CancellationToken cancellationToken = default)
        {
            if (scope.IsAll) return;
            var ids = classIds.Where(id => id != Guid.Empty).Distinct().ToList();
            var classes = await _classrooms.GetByIdsAsync(ids, cancellationToken);
            if (classes.Count != ids.Count || classes.Any(c => !scope.Includes(c.OrgUnitId)))
                throw new OperationNotAllowedException(ClassroomMessages.ClassOutsideUnits);
        }

        public async Task<IReadOnlySet<Guid>> InScopeAsync(UnitScope scope, IEnumerable<Guid> classIds, CancellationToken cancellationToken = default)
        {
            var ids = classIds.Distinct().ToList();
            if (scope.IsAll) return ids.ToHashSet();
            return (await _classrooms.GetByIdsAsync(ids, cancellationToken))
                .Where(c => scope.Includes(c.OrgUnitId)).Select(c => c.Id).ToHashSet();
        }
    }
}
