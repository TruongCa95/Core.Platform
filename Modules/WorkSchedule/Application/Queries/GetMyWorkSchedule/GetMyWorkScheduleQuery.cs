using MediatR;
using Modules.WorkSchedule.Application.Queries.GetWorkSchedule;

namespace Modules.WorkSchedule.Application.Queries.GetMyWorkSchedule
{
    /// <summary>The caller's own schedule (the employee record linked to their login), at every unit they work in. Own data: no unit scope.</summary>
    public sealed class GetMyWorkScheduleQuery : IRequest<IReadOnlyList<WorkOccurrenceResult>>
    {
        public DateTime From { get; set; }

        public DateTime To { get; set; }
    }
}
