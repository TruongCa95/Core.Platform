using Domain.Entities;
using Domain.Enums;

namespace Domain.Entities.TimeSheet
{
    public class ClassRoomTimeSheet : BaseEntity
    {
        public int NumberOfStudent {  get; set; }
        /// <summary>
        /// Teacher who actually taught this session. Null means the class's own teacher
        /// (<see cref="ClassRoom.TeacherId"/>); set only for substitute sessions.
        /// </summary>
        public Guid? TeacherId { get; set; }

        /// <summary>
        /// Class level (pay tier) frozen at the time the class's level was changed, so past sessions keep
        /// their original pay. Null means "follow the class's current level" (<see cref="ClassRoom.Level"/>).
        /// </summary>
        public LevelEnums? Level { get; set; }

        public Guid? ClassRoomId { get; set; }
        public ClassRoom? ClassRoom { get; set; }

        public Guid? TimeSheetId { get; set; }
        public TimeSheet? TimeSheet { get; set; }
    }
}
