using MediatR;

namespace Modules.Student.Application.Commands.DeleteStudent
{
    public class DeleteStudentByIdCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }
}

