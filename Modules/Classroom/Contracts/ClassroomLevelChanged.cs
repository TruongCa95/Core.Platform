using Domain.Enums;
using MediatR;

namespace Modules.Classroom.Contracts
{
    /// <summary>The class's level changed; sessions already taught must keep being paid at <see cref="OldLevel"/>. Published inside the request before the unit of work saves, so the handlers' changes are saved with the class change.</summary>
    public sealed record ClassroomLevelChanged(Guid ClassroomId, LevelEnums OldLevel, LevelEnums NewLevel) : INotification;
}
