using BuildingBlocks.Helpers;
using BuildingBlocks.Models;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Audit.Application.Services;
using Modules.Organization.Contracts;

namespace Modules.Audit.Application.Queries.GetAuditEntries
{
    public sealed class GetAuditEntriesQueryHandler : IRequestHandler<GetAuditEntriesQuery, PagedResult<AuditEntryResult>>
    {
        private const int MaxPageSize = 100;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditUnitFilter _units;
        private readonly IEmployeeAssignmentSource _employees;

        public GetAuditEntriesQueryHandler(IUnitOfWork unitOfWork, IAuditUnitFilter units, IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _units = units;
            _employees = employees;
        }

        public async Task<PagedResult<AuditEntryResult>> Handle(GetAuditEntriesQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
            var result = new PagedResult<AuditEntryResult> { Page = page, PageSize = pageSize };

            var scope = await _units.NarrowAsync(request.Scope, request.OrgUnitId, cancellationToken);
            if (scope.IsNone) return result;

            var query = _unitOfWork.AuditEntries.GetAll();
            if (!scope.IsAll)
            {
                var units = scope.Units.ToList();
                query = query.Where(l => l.OrgUnitId != null && units.Contains(l.OrgUnitId.Value));
            }
            if (!string.IsNullOrWhiteSpace(request.Module)) query = query.Where(l => l.Module == request.Module);
            if (!string.IsNullOrWhiteSpace(request.EntityType)) query = query.Where(l => l.EntityType == request.EntityType);
            if (!string.IsNullOrWhiteSpace(request.EntityKey)) query = query.Where(l => l.EntityKey == request.EntityKey);
            if (request.ActorUserId is { } actor) query = query.Where(l => l.ActorUserId == actor);
            if (request.EmployeeId is { } employee) query = query.Where(l => l.SubjectEmployeeId == employee);
            if (request.From is { } from)
            {
                var start = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(from.Date, DateTimeKind.Unspecified), VietnamTime.Zone);
                query = query.Where(l => l.OccurredAtUtc >= start);
            }
            if (request.To is { } to)
            {
                var end = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(to.Date.AddDays(1), DateTimeKind.Unspecified), VietnamTime.Zone);
                query = query.Where(l => l.OccurredAtUtc < end);
            }

            result.TotalCount = await query.CountAsync(cancellationToken);
            result.TotalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
            var lines = await query.OrderByDescending(l => l.OccurredAtUtc).ThenBy(l => l.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

            var people = (await _employees.GetEmployeesAsync(lines.Where(l => l.SubjectEmployeeId.HasValue).Select(l => l.SubjectEmployeeId!.Value).Distinct().ToList(), cancellationToken))
                .ToDictionary(e => e.Id, e => e.FullName);
            result.Items = lines.Select(l => new AuditEntryResult(
                l.Id, l.OccurredAtUtc.AsUtc(), l.ActorUserId, l.ActorName, l.Module, l.EntityType, l.EntityKey, l.Action, l.Summary, l.Before, l.After, l.Reason,
                l.OrgUnitId, l.SubjectEmployeeId, l.SubjectEmployeeId is { } id && people.TryGetValue(id, out var name) ? name : null)).ToList();
            return result;
        }
    }
}
