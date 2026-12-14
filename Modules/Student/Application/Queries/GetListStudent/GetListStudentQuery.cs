using BuildingBlocks.Models;
using MediatR;

namespace Modules.Student.Application.Queries.GetListStudent
{
    public class GetListStudentQuery : UserContextQuery<PagedResult<GetListStudentQueryResult>>
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? Search { get; set; }

        public bool? IsActive { get; set; }

        public Guid? ClassroomId { get; set; }
    }
}
