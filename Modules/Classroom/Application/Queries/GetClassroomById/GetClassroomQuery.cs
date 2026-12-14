using MediatR;

namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    public class GetClassroomQuery : IRequest<GetClassroomQueryResult>
    {
        public Guid ClassrooId { get; set; }
    }
}
