using Domain.Enums;
using MediatR;

namespace Modules.Classroom.Contracts
{
    /// <summary>The class was removed from the class list (soft-deleted). Published inside the request before the unit of work saves, so the handlers' changes are saved with the class change.</summary>
    public sealed record ClassroomDeleted(Guid ClassroomId) : INotification;
}
