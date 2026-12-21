using Domain.Enums;
using MediatR;

namespace Modules.Classroom.Application.Commands.CreateClassroom
{
    public class CreateClassroomCommand : IRequest<Guid>, BuildingBlocks.Identity.IReferencesUsers
    {

        public string ClassCode { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string ClassName { get; set; } = string.Empty;

        public LevelEnums Level { get; set; }

        public int NumberOfStudent { get; set; } = 1;

        public ClassRoomStatusEnums Status { get; set; } = ClassRoomStatusEnums.Active;

        public decimal Allowance { get; set; } = 0;

        public Guid? TeacherId { get; set; }

        public IEnumerable<Guid?> ReferencedUserIds() => new[] { TeacherId };
    }
}
