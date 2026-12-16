

namespace Modules.Student.Contracts
{
    /// <summary>Read access to students and enrolments for other modules, so they never read those tables themselves.</summary>
    public interface IStudentQueries
    {
        /// <summary>The students among <paramref name="ids"/> that exist (inactive ones included).</summary>
        Task<IReadOnlyList<StudentSummary>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

        /// <summary>Active enrolments of the given students in the given classes.</summary>
        Task<IReadOnlyList<Enrolment>> GetActiveEnrolmentsAsync(
            IReadOnlyCollection<Guid> classIds, IReadOnlyCollection<Guid> studentIds, CancellationToken cancellationToken = default);
    }
}
