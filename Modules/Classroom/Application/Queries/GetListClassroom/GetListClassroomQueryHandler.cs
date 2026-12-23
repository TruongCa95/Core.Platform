using System.Security.Claims;
using Domain.Repositories;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Models;

namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    public class GetListClassroomQueryHandler : IRequestHandler<GetListClassroomQuery, PagedResult<GetListClassroomQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetListClassroomQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<PagedResult<GetListClassroomQueryResult>> Handle(GetListClassroomQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var query = _unitOfWork.Classrooms.GetListByCondition(x => x.IsActive)
                    .OrderByDescending(x => x.CreatedDate)
                    .AsQueryable();

                var scope = request.Scope.Narrow(request.OrgUnitId);
                if (!scope.IsAll)
                {
                    var centers = scope.Units.ToList();
                    query = query.Where(x => x.OrgUnitId != null && centers.Contains(x.OrgUnitId.Value));
                }
                if (request.DeliveryMode is { } mode) query = query.Where(x => x.DeliveryMode == mode);

                if (!string.IsNullOrWhiteSpace(request.Search))
                {
                    var search = request.Search.Trim();
                    query = query.Where(x => x.ClassName.Contains(search) || x.ClassCode.Contains(search) || x.Location.Contains(search));
                }

                var totalCount = await query.CountAsync(cancellationToken);
                var page = request.Page <= 0 ? 1 : request.Page;
                var pageSize = request.PageSize <= 0 ? 20 : request.PageSize;
                var classrooms = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

                return new PagedResult<GetListClassroomQueryResult>
                {
                    Items = classrooms.Select(x => new GetListClassroomQueryResult
                    {
                        Id = x.Id,
                        ClassCode = x.ClassCode,
                        ClassName = x.ClassName,
                        Location = x.Location,
                        NumberOfStudent = x.NumberOfStudent,
                        Level = (int)x.Level,
                        Status = (int)x.Status,
                        Allowance = x.Allowance,
                        TeacherId = x.TeacherId,
                        OrgUnitId = x.OrgUnitId,
                        DeliveryMode = (int)x.DeliveryMode
                    }).ToList(),
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                };
            }

            catch (Exception)
            {

                throw;
            }

        }
    }
}
