using System.Security.Claims;
using Domain.Repositories;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Models;

namespace Modules.Student.Application.Queries.GetListStudent
{
    public class GetListStudentQueryHandler : IRequestHandler<GetListStudentQuery, PagedResult<GetListStudentQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetListStudentQueryHandler(IUnitOfWork unitOfWork) 
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<PagedResult<GetListStudentQueryResult>> Handle(GetListStudentQuery request, CancellationToken cancellationToken)
        {
            var query = _unitOfWork.Students.GetListByCondition(x => true)
                .OrderByDescending(x => x.CreatedDate)
                .AsQueryable();

            // TODO: Non-full access student restriction logic commented out for future implementation
            // if (!request.IsFullAccess && request.CurrentUserId.HasValue && request.CurrentUserId.Value != Guid.Empty)
            // {
            //     var teacherId = request.CurrentUserId.Value;
            // 
            //     var studentIdsFromEnrolment = await _unitOfWork.StudentClasses
            //         .GetListByCondition(sc => sc.IsActive && sc.TeacherId == teacherId)
            //         .Select(sc => sc.StudentId)
            //         .ToListAsync(cancellationToken);
            // 
            //     var classIdsFromClassrooms = await _unitOfWork.Classrooms
            //         .GetListByCondition(c => c.IsActive && c.TeacherId == teacherId)
            //         .Select(c => c.Id)
            //         .ToListAsync(cancellationToken);
            // 
            //     var studentIdsFromClasses = await _unitOfWork.StudentClasses
            //         .GetListByCondition(sc => sc.IsActive && classIdsFromClassrooms.Contains(sc.ClassId))
            //         .Select(sc => sc.StudentId)
            //         .ToListAsync(cancellationToken);
            // 
            //     var allowedStudentIds = studentIdsFromEnrolment
            //         .Concat(studentIdsFromClasses)
            //         .Distinct()
            //         .ToList();
            // 
            //     query = query.Where(x => allowedStudentIds.Contains(x.Id));
            // }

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
