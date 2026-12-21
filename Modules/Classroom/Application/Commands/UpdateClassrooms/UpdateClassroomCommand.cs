using Domain.Enums;
using MediatR;

namespace Modules.Classroom.Application.Commands.UpdateClassrooms
{
    public class UpdateClassroomCommand : IRequest<bool>, BuildingBlocks.Identity.IReferencesUsers
    {
        public Guid Id { get; set; }

        public string? ClassCode { get; set; }

        public string? ClassName { get; set; }

        public string? Location { get; set; }

        public int NumberOfStudent { get; set; }

        public LevelEnums Level { get; set; }

        public ClassRoomStatusEnums Status { get; set; } = ClassRoomStatusEnums.Active;

        public decimal Allowance { get; set; } = 0;

        public Guid? TeacherId { get; set; }

        public IEnumerable<Guid?> ReferencedUserIds() => new[] { TeacherId };
    }
}
