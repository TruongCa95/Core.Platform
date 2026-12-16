using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;

namespace Modules.Classroom.Application.Services
{
    public sealed class ClassroomQueries : IClassroomQueries
    {
        private readonly IUnitOfWork _unitOfWork;

        public ClassroomQueries(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ClassroomSummary?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
            (await GetByIdsAsync(new[] { id }, cancellationToken)).FirstOrDefault();

        public async Task<IReadOnlyList<ClassroomSummary>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0) return Array.Empty<ClassroomSummary>();
            return await _unitOfWork.Classrooms.GetAll()
                .Where(c => ids.Contains(c.Id))
                .Select(c => new ClassroomSummary(
                    c.Id, c.ClassCode, c.ClassName, c.Status, !c.IsActive, c.Location, c.Level, c.Allowance, c.TeacherId, c.NumberOfStudent))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Guid>> GetIdsOfTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default) =>
            await _unitOfWork.Classrooms.GetAll()
                .Where(c => c.TeacherId == teacherId)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);
    }
}
