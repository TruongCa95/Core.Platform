namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    public class GetListClassroomQueryResult
    {
        public Guid Id { get; set; }

        public string ClassCode { get; set; } = string.Empty;

        public string ClassName { get; set; } = string.Empty;

        public string Location {  get; set; } = string.Empty;

        public int NumberOfStudent {  get; set; }

        public int Level { get; set; }

        public int Status { get; set; }

        public decimal Allowance { get; set; }

        public Guid? TeacherId { get; set; }

        public Guid? OrgUnitId { get; set; }

        public int DeliveryMode { get; set; }
    }
}
