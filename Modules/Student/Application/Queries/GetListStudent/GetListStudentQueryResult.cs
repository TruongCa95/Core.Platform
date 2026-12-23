namespace Modules.Student.Application.Queries.GetListStudent
{
    public class GetListStudentQueryResult
    {
        public Guid? OrgUnitId { get; set; }

        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Grade { get; set; } = string.Empty;

        public string Review {  get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public List<Guid> ClassroomIds { get; set; } = new List<Guid>();
    }
}
