using System.Data;
using BuildingBlocks.Models;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Student.Application.Services;

namespace Modules.Student.Application.Commands.CreateStudents
{
    public class CreateStudentCommandHandler : IRequestHandler<CreateStudentCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEnrolmentScope _enrolmentScope;

        public CreateStudentCommandHandler(IUnitOfWork unitOfWork, IEnrolmentScope enrolmentScope)
        {
            _unitOfWork = unitOfWork;
            _enrolmentScope = enrolmentScope;
        }

        public async Task<Guid> Handle(CreateStudentCommand request, CancellationToken cancellationToken)
        {
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();
            var classIds = (request.ClassroomIds ?? new List<Guid>()).Distinct().ToList();
            await _enrolmentScope.EnsureChangedClassesInScopeAsync(request.Scope, classIds, cancellationToken);

            var isExist = await _unitOfWork.Students.GetOne(x => x.IsActive && x.Name == request.Name);
            if (isExist != null)
            {
                throw new DuplicateNameException();
            }

            var student = new Students
            {
                Grade = request.Grade ?? string.Empty,
                Review = request.Review ?? string.Empty,
                Name = request.Name,
                IsActive = request.IsActive ?? true,
                OrgUnitId = request.OrgUnitId,
            };

            await _unitOfWork.Students.AddAsync(student);

            if (classIds.Count > 0)
            {
                var relationship = classIds.Select(x => new StudentClasses
                {
                    StudentId = student.Id,
                    ClassId = x
                });

                await _unitOfWork.StudentClasses.AddRangeAsync(relationship);
            }

            await _unitOfWork.CompleteAsync();
            return student.Id;
        }
    }
}
