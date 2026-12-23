using System.Data;
using BuildingBlocks.Models;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;

namespace Modules.Classroom.Application.Commands.CreateClassroom
{
    public class CreateClassroomCommandHandler : IRequestHandler<CreateClassroomCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        public CreateClassroomCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateClassroomCommand request, CancellationToken cancellationToken)
        {
            // Only in a unit of the caller's scope (HR extension).
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();

            var isExist = await _unitOfWork.Classrooms.GetOne(x => x.IsActive && x.ClassCode == request.ClassCode);
            if (isExist != null)
            {
                throw new DuplicateNameException();
            }
            var classroom = new ClassRoom
            {
                Id = Guid.NewGuid(),
                ClassCode = request.ClassCode,
                ClassName = request.ClassName,
                NumberOfStudent = request.NumberOfStudent,
                Location = request.Location,
                Level = request.Level,
                Status = request.Status,
                Allowance = request.Allowance,
                TeacherId = request.TeacherId,
                OrgUnitId = request.OrgUnitId,
                DeliveryMode = request.DeliveryMode
            };

            await _unitOfWork.Classrooms.AddAsync(classroom);
            await _unitOfWork.CompleteAsync();
            return classroom.Id;
        }
    }
}
