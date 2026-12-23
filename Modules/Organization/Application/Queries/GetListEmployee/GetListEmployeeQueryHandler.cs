using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Services;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Queries.GetListEmployee
{
    public sealed class GetListEmployeeQueryHandler : IRequestHandler<GetListEmployeeQuery, PagedResult<EmployeeResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPermissionService _permissions;
        private readonly IEmployeeReader _employees;

        public GetListEmployeeQueryHandler(IUnitOfWork unitOfWork, IPermissionService permissions, IEmployeeReader employees)
        {
            _unitOfWork = unitOfWork;
            _permissions = permissions;
            _employees = employees;
        }

        public async Task<PagedResult<EmployeeResult>> Handle(GetListEmployeeQuery request, CancellationToken cancellationToken)
        {
            var scope = request.Scope.Narrow(request.OrgUnitId);
            var query = _employees.Visible(scope);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();
                query = query.Where(e => e.FullName.Contains(search) || e.Code.Contains(search));
            }
            if (request.Status is { } status) query = query.Where(e => e.Status == status);
            if (request.PositionId != null || request.OnDate != null)
            {
                var day = request.OnDate?.Date;
                var assignments = _unitOfWork.EmployeeAssignments.GetAll().Where(a => a.IsActive);
                if (request.PositionId is { } positionId) assignments = assignments.Where(a => a.PositionId == positionId);
                if (day != null) assignments = assignments.Where(a => a.EffectiveFrom <= day && (a.EffectiveTo == null || a.EffectiveTo >= day));
                if (!scope.IsAll)
                {
                    var centers = scope.Units.ToList();
                    assignments = assignments.Where(a => centers.Contains(a.OrgUnitId));
                }
                var matching = assignments.Select(a => a.EmployeeId);
                query = query.Where(e => matching.Contains(e.Id));
            }

            var page = request.Page <= 0 ? 1 : request.Page;
            var pageSize = request.PageSize is <= 0 or > 200 ? 20 : request.PageSize;
            var total = await query.CountAsync(cancellationToken);
            var employees = await query.OrderBy(e => e.FullName).ThenBy(e => e.Code)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

            var assignmentScope = await _permissions.GetScopeAsync(OrganizationAuthorizationCatalog.AssignmentManage, cancellationToken);
            return new PagedResult<EmployeeResult>
            {
                Items = await _employees.ToResultsAsync(employees, assignmentScope, cancellationToken),
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize)
            };
        }
    }
}
