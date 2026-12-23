using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;

namespace Modules.Classroom.Application.Commands.DeleteClassroom
{
    public class DeleteClassroomByIdCommandHandler : IRequestHandler<DeleteClassroomByIdCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPublisher _publisher;

        public DeleteClassroomByIdCommandHandler(IUnitOfWork unitOfWork, IPublisher publisher)
        {
            _unitOfWork = unitOfWork;
            _publisher = publisher;
        }

        public async Task<bool> Handle(DeleteClassroomByIdCommand request, CancellationToken cancellationToken)
        {
            var classroom = await _unitOfWork.Classrooms.GetOne(x => x.IsActive && x.Id == request.Id);
            if (classroom == null || !request.Scope.Includes(classroom.OrgUnitId))
            {
                return false;
            }

            classroom.IsActive = false;
            classroom.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.Classrooms.UpdateAsync(classroom);

            // The Student module ends the enrolments in this class (saved together with the class below).
            await _publisher.Publish(new ClassroomDeleted(classroom.Id), cancellationToken);

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
