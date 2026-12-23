using BuildingBlocks.Models;
using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using System.Data;

namespace Modules.Classroom.Application.Commands.UpdateClassrooms
{
    public class UpdateClassroomCommandHandler : IRequestHandler<UpdateClassroomCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;

        public UpdateClassroomCommandHandler(IUnitOfWork unitOfWork, IPublisher publisher)
        {
            _unitOfWork = unitOfWork;
            _publisher = publisher;
        }

        public async Task<bool> Handle(UpdateClassroomCommand request, CancellationToken cancellationToken)
        {
            var classroom = await _unitOfWork.Classrooms.GetOne(x => x.IsActive && x.Id == request.Id);
            if (classroom == null || !request.Scope.Includes(classroom.OrgUnitId))
            {
                return false;
            }

            // When the class code changes, make sure no other active classroom already uses it.
            if (!string.IsNullOrWhiteSpace(request.ClassCode) && request.ClassCode != classroom.ClassCode)
            {
                var duplicate = await _unitOfWork.Classrooms
                    .GetOne(x => x.IsActive && x.Id != request.Id && x.ClassCode == request.ClassCode);
                if (duplicate != null)
                {
                    throw new DuplicateNameException();
                }
                classroom.ClassCode = request.ClassCode;
            }

            // Moving the class to another unit needs the scope of that unit too (the current one was checked above).
            if (request.OrgUnitId is { } orgUnitId && orgUnitId != classroom.OrgUnitId)
            {
                if (!request.Scope.Includes(orgUnitId)) throw new OperationNotAllowedException();
                classroom.OrgUnitId = orgUnitId;
            }
            if (request.DeliveryMode is { } mode) classroom.DeliveryMode = mode;

            var oldLevel = classroom.Level;

            classroom.ClassName = request.ClassName ?? string.Empty;
            classroom.Location = request.Location ?? string.Empty;
            classroom.NumberOfStudent = request.NumberOfStudent;
            classroom.Level = request.Level;
            classroom.Status = request.Status;
            classroom.Allowance = request.Allowance;
            classroom.TeacherId = request.TeacherId;
            classroom.UpdatedDate = DateTime.UtcNow;

            await _unitOfWork.Classrooms.UpdateAsync(classroom);

            // Data other modules keep about the class follows through events (handled by Timesheet and Student), and
            // is saved together with the class below.
            if (oldLevel != request.Level)
            {
                // Sessions already taught keep the old level, so they are not re-priced.
                await _publisher.Publish(new ClassroomLevelChanged(classroom.Id, oldLevel, request.Level), cancellationToken);
            }
            if (request.TeacherId is { } teacherId)
            {
                await _publisher.Publish(new ClassroomTeacherChanged(classroom.Id, teacherId), cancellationToken);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
