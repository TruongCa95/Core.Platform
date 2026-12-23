namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    public class GetClassroomQueryResult
    {
        public Guid Id { get; set; }

        public string ClassName { get; set; } =  string.Empty;

        public string ClassCode { get; set; } = string.Empty;

        public int NumberOfStudent {  get; set; }

        public int Status { get; set; }
        public decimal Allowance { get; set; }

        public Guid? OrgUnitId { get; set; }

        public int DeliveryMode { get; set; }
    }
}
