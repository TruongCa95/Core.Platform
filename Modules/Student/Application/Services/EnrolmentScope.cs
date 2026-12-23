using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Modules.Classroom.Contracts;

namespace Modules.Student.Application.Services
{
    public sealed class EnrolmentScope : IEnrolmentScope
    {
        private readonly IClassroomQueries _classrooms;

        public EnrolmentScope(IClassroomQueries classrooms) => _classrooms = classrooms;

        public async Task EnsureChangedClassesInScopeAsync(UnitScope scope, IReadOnlyCollection<Guid> changedClassIds,
            CancellationToken cancellationToken = default)
        {
            if (scope.IsAll || changedClassIds.Count == 0) return;
            var classes = await _classrooms.GetByIdsAsync(changedClassIds, cancellationToken);
            if (classes.Count != changedClassIds.Count || classes.Any(c => !scope.Includes(c.OrgUnitId)))
                throw new OperationNotAllowedException();
        }
    }
}
