using MediatR;

namespace Modules.Classroom.Application.Commands.DeleteClassroom
{
    public class DeleteClassroomByIdCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }
}
