using BuildingBlocks.Helpers;
using MediatR;

namespace Modules.WorkSchedule.Application.Queries.GetWorkTimeZones
{
    public sealed class GetWorkTimeZonesQueryHandler : IRequestHandler<GetWorkTimeZonesQuery, List<WorkTimeZoneResult>>
    {
        public Task<List<WorkTimeZoneResult>> Handle(GetWorkTimeZonesQuery request, CancellationToken cancellationToken) =>
            Task.FromResult(TimeZoneInfo.GetSystemTimeZones()
                .OrderBy(z => z.BaseUtcOffset).ThenBy(z => z.DisplayName, StringComparer.Ordinal)
                .Select(z => new WorkTimeZoneResult(z.Id, z.DisplayName, z.Id == VietnamTime.Zone.Id))
                .ToList());
    }
}
