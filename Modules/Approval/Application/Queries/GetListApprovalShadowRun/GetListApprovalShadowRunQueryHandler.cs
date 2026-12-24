using BuildingBlocks.Models;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Approval.Application.Queries.GetListApprovalShadowRun
{
    public sealed class GetListApprovalShadowRunQueryHandler : IRequestHandler<GetListApprovalShadowRunQuery, PagedResult<GetListApprovalShadowRunQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetListApprovalShadowRunQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<PagedResult<GetListApprovalShadowRunQueryResult>> Handle(GetListApprovalShadowRunQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);
            var result = new PagedResult<GetListApprovalShadowRunQueryResult> { Page = page, PageSize = pageSize };
            if (request.Scope.IsNone) return result;

            var query = _unitOfWork.ApprovalShadowRuns.GetAll();
            if (!string.IsNullOrWhiteSpace(request.ProcessType)) query = query.Where(r => r.ProcessType == request.ProcessType);
            if (request.Year is { } year) query = query.Where(r => r.Year == year);
            if (request.Month is { } month) query = query.Where(r => r.Month == month);
            var rows = await query.OrderByDescending(r => r.OccurredAt).ToListAsync(cancellationToken);

            // A run is visible only when every unit it involves is in scope; one with no unit (not resolved) only to a tenant-wide holder.
            var visible = rows.Select(r => (Row: r, Units: ParseUnits(r.UnitIds)))
                .Where(x => request.Scope.IsAll || (x.Units.Count > 0 && x.Units.All(u => request.Scope.Units.Contains(u))))
                .ToList();
            result.TotalCount = visible.Count;
            result.TotalPages = (int)Math.Ceiling(visible.Count / (double)pageSize);
            result.Items = visible.Skip((page - 1) * pageSize).Take(pageSize).Select(x => new GetListApprovalShadowRunQueryResult
            {
                Id = x.Row.Id, ProcessType = x.Row.ProcessType, BusinessKey = x.Row.BusinessKey, Year = x.Row.Year, Month = x.Row.Month, Outcome = x.Row.Outcome,
                UnitIds = x.Units, DefinitionVersionId = x.Row.DefinitionVersionId, ResolutionJson = x.Row.ResolutionJson, OccurredAt = x.Row.OccurredAt
            }).ToList();
            return result;
        }

        private static List<Guid> ParseUnits(string text) =>
            text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(s => Guid.TryParse(s, out var id) ? id : Guid.Empty).Where(g => g != Guid.Empty).ToList();
    }
}
