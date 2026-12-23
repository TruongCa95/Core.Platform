using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Models;
using Modules.Classroom.Contracts;

namespace Modules.Student.Application.Queries.GetListStudent
{
    public class GetListStudentQueryHandler : IRequestHandler<GetListStudentQuery, PagedResult<GetListStudentQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;

        public GetListStudentQueryHandler(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
        }

        public async Task<PagedResult<GetListStudentQueryResult>> Handle(GetListStudentQuery request, CancellationToken cancellationToken)
        {
            var query = _unitOfWork.Students.GetListByCondition(x => true)
                .OrderByDescending(x => x.CreatedDate)
                .AsQueryable();

            var scope = request.Scope.Narrow(request.OrgUnitId);
            var classInScope = request.ClassroomId is { } classId && classId != Guid.Empty
                && await _classrooms.FindAsync(classId, cancellationToken) is { } room && request.Scope.Includes(room.OrgUnitId);
            if (!scope.IsAll && !classInScope)
            {
                var centers = scope.Units.ToList();
                query = query.Where(x => x.OrgUnitId != null && centers.Contains(x.OrgUnitId.Value));
            }

            if (request.IsActive.HasValue)
            {
                query = query.Where(x => x.IsActive == request.IsActive.Value);
            }

            if (request.ClassroomId.HasValue && request.ClassroomId.Value != Guid.Empty)
            {
                var targetClassId = request.ClassroomId.Value;
                var studentIdsInClass = _unitOfWork.StudentClasses
                    .GetListByCondition(sc => sc.ClassId == targetClassId && sc.IsActive)
                    .Select(sc => sc.StudentId);
                query = query.Where(x => studentIdsInClass.Contains(x.Id));
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(x => x.Name.Contains(search) || x.Grade.Contains(search) || x.Review.Contains(search));
            }

            var totalCount = await query.CountAsync(cancellationToken);
            var page = request.Page <= 0 ? 1 : request.Page;
            var pageSize = request.PageSize <= 0 ? 20 : request.PageSize;
            var students = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

            // Load the active classroom enrolments for the students on this page so the client
            // can pre-populate the "classes" field when editing.
            var studentIds = students.Select(s => s.Id).ToList();
            var enrolments = await _unitOfWork.StudentClasses
                .GetListByConditionAsync(x => x.IsActive && studentIds.Contains(x.StudentId));
            var classIdsByStudent = enrolments
                .GroupBy(x => x.StudentId)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ClassId).ToList());

            return new PagedResult<GetListStudentQueryResult>
            {
                Items = students.Select(s => new GetListStudentQueryResult
                {
                    Id = s.Id,
                    Name = s.Name,
                    Grade = s.Grade,
                    Review = s.Review,
                    IsActive = s.IsActive,
                    OrgUnitId = s.OrgUnitId,
                    ClassroomIds = classIdsByStudent.TryGetValue(s.Id, out var ids) ? ids : new List<Guid>()
                }).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };
        }
    }
}
