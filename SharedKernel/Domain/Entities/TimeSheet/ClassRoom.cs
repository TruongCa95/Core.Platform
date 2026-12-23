using Domain.Entities;
using Domain.Enums;

namespace Domain.Entities.TimeSheet
{
    public class ClassRoom : BaseEntity
    {
        public string ClassCode { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string ClassName { get; set; } = string.Empty;

        public int NumberOfStudent { get; set; } = 1;

        public LevelEnums Level { get; set; }

        public ClassRoomStatusEnums Status { get; set; } = ClassRoomStatusEnums.Active;

        public decimal Allowance { get; set; } = 0;

        public Guid? TeacherId { get; set; }

        /// <summary>
        /// The unit the class belongs to (HR extension, Phase 1; a unit id of the Auth service, no foreign key).
        /// Its schedules, sessions and KPI belong to the same unit. Null only for classes not assigned yet: those are
        /// visible to tenant-wide users only.
        /// </summary>
        public Guid? OrgUnitId { get; set; }

        public DeliveryModeEnums DeliveryMode { get; set; } = DeliveryModeEnums.AtCenter;
    }
}
