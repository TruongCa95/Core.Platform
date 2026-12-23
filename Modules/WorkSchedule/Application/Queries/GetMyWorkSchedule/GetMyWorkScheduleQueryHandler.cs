using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Queries.GetWorkSchedule;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Queries.GetMyWorkSchedule
{
    public sealed class GetMyWorkScheduleQueryHandler : IRequestHandler<GetMyWorkScheduleQuery, IReadOnlyList<WorkOccurrenceResult>>
    {
        private readonly ICurrentUserService _currentUser;
        private readonly IEmployeeAssignmentSource _employees;
        private readonly IWorkScheduleReader _reader;
        private readonly IWorkOccurrenceMapper _mapper;

        public GetMyWorkScheduleQueryHandler(ICurrentUserService currentUser, IEmployeeAssignmentSource employees, IWorkScheduleReader reader, IWorkOccurrenceMapper mapper)
        {
            _currentUser = currentUser;
            _employees = employees;
            _reader = reader;
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<WorkOccurrenceResult>> Handle(GetMyWorkScheduleQuery request, CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            var me = user.UserId is { } userId ? await _employees.FindByUserAsync(userId, cancellationToken) : null;
            if (me == null) throw new KeyNotFoundException(WorkScheduleMessages.NoEmployeeForLogin);
            // Only this person's sessions, wherever they work; the permission is not unit-scoped.
            var sessions = await _reader.GetAsync(request.From, request.To, UnitScope.All, me.Id, cancellationToken);
            return await _mapper.ToResultsAsync(sessions, cancellationToken);
        }
    }
}
