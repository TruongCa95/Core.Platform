using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Student.Application.Services;

namespace Modules.Student.Application.Commands.UpdateStudents
{
    public class UpdateStudentCommandHandler : IRequestHandler<UpdateStudentCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEnrolmentScope _enrolmentScope;

        public UpdateStudentCommandHandler(IUnitOfWork unitOfWork, IEnrolmentScope enrolmentScope)
        {
            _unitOfWork = unitOfWork;
            _enrolmentScope = enrolmentScope;
        }

        public async Task<bool> Handle(UpdateStudentCommand request, CancellationToken cancellationToken)
        {
            var student = await _unitOfWork.Students.GetOne(x => x.Id == request.Id);
            // A student of a unit outside the caller's scope looks the same as a missing one (404).
            if (student == null || !request.Scope.Includes(student.OrgUnitId))
            {
                return false;
            }
            if (request.OrgUnitId is { } orgUnitId && orgUnitId != student.OrgUnitId)
            {
                if (!request.Scope.Includes(orgUnitId)) throw new OperationNotAllowedException();
                student.OrgUnitId = orgUnitId;
            }

            if (request.Name != null)
            {
                student.Name = request.Name;
            }
            if (request.Grade != null)
            {
                student.Grade = request.Grade;
            }
            if (request.Review != null)
            {
                student.Review = request.Review;
            }
            if (request.IsActive.HasValue)
            {
                student.IsActive = request.IsActive.Value;
            }
            student.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.Students.UpdateAsync(student);

            // Reconcile classroom enrolments only when the caller sends the list.
            if (request.ClassroomIds != null)
            {
                await ReconcileEnrolments(student.Id, request.ClassroomIds, request.Scope, cancellationToken);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        private async Task ReconcileEnrolments(Guid studentId, List<Guid> desiredClassIds, UnitScope scope, CancellationToken cancellationToken)
        {
            var desired = desiredClassIds.Distinct().ToList();

            // Load every enrolment row (active or not) so we can reactivate soft-deleted ones
            // instead of creating duplicates.
            var existing = await _unitOfWork.StudentClasses
                .GetListByConditionAsync(x => x.StudentId == studentId);

            // Only the classes this change enrols in or removes from must be in the caller's scope.
            var active = existing.Where(x => x.IsActive).Select(x => x.ClassId).ToHashSet();
            var changed = desired.Where(id => !active.Contains(id)).Concat(active.Where(id => !desired.Contains(id))).Distinct().ToList();
            await _enrolmentScope.EnsureChangedClassesInScopeAsync(scope, changed, cancellationToken);

            foreach (var enrolment in existing)
            {
                var shouldBeActive = desired.Contains(enrolment.ClassId);
                if (enrolment.IsActive != shouldBeActive)
                {
                    enrolment.IsActive = shouldBeActive;
                    enrolment.UpdatedDate = DateTime.UtcNow;
                    await _unitOfWork.StudentClasses.UpdateAsync(enrolment);
                }
            }

            var existingClassIds = existing.Select(x => x.ClassId).ToHashSet();
            var toAdd = desired
                .Where(classId => !existingClassIds.Contains(classId))
                .Select(classId => new StudentClasses
                {
                    StudentId = studentId,
                    ClassId = classId
                })
                .ToList();

            if (toAdd.Count > 0)
            {
                await _unitOfWork.StudentClasses.AddRangeAsync(toAdd);
            }
        }
    }
}
