using MediatR;

namespace Modules.Payroll.Application.Commands.UpsertRevenueEntry
{
    /// <summary>Adds a revenue figure (no Id) or changes one.</summary>
    public class UpsertRevenueEntryCommand : IRequest<Guid>
    {
        public Guid? Id { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        /// <summary>The class it was collected for; null for revenue not tied to a class.</summary>
        public Guid? ClassroomId { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
    }
}
