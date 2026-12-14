using MediatR;

namespace Modules.Student.Application.Commands.CreateStudents
{
    public class CreateStudentCommand : IRequest<Guid>
    {
        public string Name { get; set; } = string.Empty;

        public string Grade { get; set; } = string.Empty;

        public string Review {  get; set; } = string.Empty;

        public bool? IsActive { get; set; } = true;

        public List<Guid> ClassroomIds { get; set; } = new List<Guid>();

        public Guid? TeacherId { get; set; }
    }
}
