using BuildingBlocks.Authorization.Enforcement;

namespace Modules.Student.Application.Services
{
    /// <summary>
    /// A caller with a role in some units only may enrol students in, or remove them from, classes of those units
    /// (HR extension). Enrolments in other units' classes that the change leaves alone are not their concern.
    /// </summary>
    public interface IEnrolmentScope
    {
        /// <exception cref="BuildingBlocks.Models.OperationNotAllowedException">One of the changed classes is outside the scope (403).</exception>
        Task EnsureChangedClassesInScopeAsync(UnitScope scope, IReadOnlyCollection<Guid> changedClassIds,
            CancellationToken cancellationToken = default);
    }
}
