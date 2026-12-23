using MediatR;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Queries.GetWorkConflicts
{
    public sealed class GetWorkConflictsQueryHandler : IRequestHandler<GetWorkConflictsQuery, IReadOnlyList<WorkConflictResult>>
    {
        private readonly IWorkScheduleReader _reader;
        private readonly IWorkUnitFilter _units;
        private readonly IWorkConflictFinder _finder;
        private readonly IWorkOccurrenceMapper _mapper;

        public GetWorkConflictsQueryHandler(IWorkScheduleReader reader, IWorkUnitFilter units, IWorkConflictFinder finder, IWorkOccurrenceMapper mapper)
        {
            _reader = reader;
            _units = units;
            _finder = finder;
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<WorkConflictResult>> Handle(GetWorkConflictsQuery request, CancellationToken cancellationToken)
        {
            var scope = await _units.NarrowAsync(request.Scope, request.OrgUnitId, cancellationToken);
            var sessions = await _reader.GetAsync(request.From, request.To, scope, null, cancellationToken);
            var conflicts = await _finder.FindAsync(sessions, includeReviewed: false, cancellationToken);
            if (conflicts.Count == 0) return Array.Empty<WorkConflictResult>();

            var names = (await _mapper.ToResultsAsync(conflicts.Select(c => c.Work).DistinctBy(w => w.SourceKey).ToList(), cancellationToken))
                .ToDictionary(r => r.SourceKey, r => r.EmployeeName);
            return conflicts
                .OrderBy(c => c.OverlapStartUtc)
                .Select(c => new WorkConflictResult(
                    c.Work.SourceKey, c.Work.WorkDate, c.Work.EmployeeId, names.GetValueOrDefault(c.Work.SourceKey, string.Empty), c.Work.ShiftName,
                    WorkClock.Text(c.Work.StartTime), WorkClock.Text(c.Work.EndTime), c.Work.OrgUnitId,
                    c.Teaching.Id, c.Teaching.ClassName, c.Teaching.Date, WorkClock.Text(c.Teaching.StartTime), WorkClock.Text(c.Teaching.EndTime),
                    c.OverlapStartUtc, c.OverlapEndUtc, (int)(c.OverlapEndUtc - c.OverlapStartUtc).TotalMinutes))
                .ToList();
        }
    }
}
