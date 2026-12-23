using Domain.Entities;
using Domain.Enums;

namespace Domain.Entities.TimeSheet
{
    public class Students : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Grade { get; set; } = string.Empty;

        public string Review { get; set; } = string.Empty;

        /// <summary>
        /// The unit that manages the student (HR extension, Phase 1, D1-4; a unit id of the Auth service). Null
        /// only for students not assigned yet: visible to tenant-wide users only.
        /// </summary>
        public Guid? OrgUnitId { get; set; }
    }
}
