using MediatR;

namespace Modules.Payroll.Application.Commands.DeleteTeacherTaxProfile
{
    /// <summary>Removes a version: the months it covered fall back to the version before it, or to the default type.</summary>
    public class DeleteTeacherTaxProfileCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public DeleteTeacherTaxProfileCommand(Guid id)
        {
            Id = id;
        }
    }
}
