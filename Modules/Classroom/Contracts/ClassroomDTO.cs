namespace Modules.Classroom.Contracts
{
    public class ClassroomDTO
    {
        public int NumberOfStudent { get; set; }

        public Guid ClassroomId { get; set; }

        /// <summary>Teacher who actually taught (substitute). Null/empty = the class's own teacher.</summary>
        public Guid? TeacherId { get; set; }
    }
}
