using Domain.Enums;
using MediatR;

namespace Modules.Classroom.Contracts
{
    /// <summary>The class's own teacher was set to <see cref="TeacherId"/>. Published inside the request before the unit of work saves, so the handlers' changes are saved with the class change.</summary>
    public sealed record ClassroomTeacherChanged(Guid ClassroomId, Guid TeacherId) : INotification;
}
