using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Student.Contracts;

namespace Modules.Student.Application.Services
{
    public sealed class StudentQueries : IStudentQueries
    {
        private readonly IUnitOfWork _unitOfWork;

        public StudentQueries(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<StudentSummary>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0) return Array.Empty<StudentSummary>();
            return await _unitOfWork.Students.GetAll()
                .Where(s => ids.Contains(s.Id))
                .Select(s => new StudentSummary(s.Id, s.Name, s.IsActive))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Enrolment>> GetActiveEnrolmentsAsync(
            IReadOnlyCollection<Guid> classIds, IReadOnlyCollection<Guid> studentIds, CancellationToken cancellationToken = default)
        {
            if (classIds.Count == 0 || studentIds.Count == 0) return Array.Empty<Enrolment>();
            return await _unitOfWork.StudentClasses.GetAll()
                .Where(sc => sc.IsActive && classIds.Contains(sc.ClassId) && studentIds.Contains(sc.StudentId))
                .Select(sc => new Enrolment(sc.ClassId, sc.StudentId))
                .ToListAsync(cancellationToken);
        }
    }
}
