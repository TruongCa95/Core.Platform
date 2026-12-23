using Domain.Repositories;
using MediatR;
using Modules.Classroom.Application.Messages;

namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    public class GetClassroomQueryHandler : IRequestHandler<GetClassroomQuery, GetClassroomQueryResult>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetClassroomQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<GetClassroomQueryResult> Handle(GetClassroomQuery request, CancellationToken cancellationToken)
        {
            var classroom = await _unitOfWork.Classrooms.GetByIdAsync(request.ClassrooId);
            // A class of a unit outside the caller's scope looks the same as a missing one (D1-7).
            if (classroom == null || !request.Scope.Includes(classroom.OrgUnitId))
                throw new KeyNotFoundException(ClassroomMessages.NotFound);

            return new GetClassroomQueryResult
            {
                Id = classroom.Id,
                ClassCode = classroom.ClassCode,
                ClassName = classroom.ClassName,
                NumberOfStudent = classroom.NumberOfStudent,
                Status = (int)classroom.Status,
                Allowance = classroom.Allowance,
                OrgUnitId = classroom.OrgUnitId,
                DeliveryMode = (int)classroom.DeliveryMode,
            };
        }
    }
}
