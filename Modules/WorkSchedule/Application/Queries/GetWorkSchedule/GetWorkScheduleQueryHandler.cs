using MediatR;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Queries.GetWorkSchedule
{
    public sealed class GetWorkScheduleQueryHandler : IRequestHandler<GetWorkScheduleQuery, IReadOnlyList<WorkOccurrenceResult>>
    {
        private readonly IWorkScheduleReader _reader;
        private readonly IWorkUnitFilter _units;
        private readonly IWorkOccurrenceMapper _mapper;

        public GetWorkScheduleQueryHandler(IWorkScheduleReader reader, IWorkUnitFilter units, IWorkOccurrenceMapper mapper)
        {
            _reader = reader;
            _units = units;
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<WorkOccurrenceResult>> Handle(GetWorkScheduleQuery request, CancellationToken cancellationToken)
        {
            var scope = await _units.NarrowAsync(request.Scope, request.OrgUnitId, cancellationToken);
            var sessions = await _reader.GetAsync(request.From, request.To, scope, request.EmployeeId, cancellationToken);
            return await _mapper.ToResultsAsync(sessions, cancellationToken);
        }
    }
}
