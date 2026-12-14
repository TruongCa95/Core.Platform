using BuildingBlocks.Models;
using MediatR;

namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    public class GetListClassroomQuery : UserContextQuery<PagedResult<GetListClassroomQueryResult>>
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? Search { get; set; }
    }
}
