namespace Domain.Entities.Payroll
{
    /// <summary>Revenue entered by accounting for a month, for one class or for the centre as a whole.</summary>
    public class RevenueEntry : BaseEntity
    {
        public int Year { get; set; }

        public int Month { get; set; }

        /// <summary>The class it was collected for; null for revenue not tied to a class.</summary>
        public Guid? ClassroomId { get; set; }

        public decimal Amount { get; set; }

        public string Note { get; set; } = string.Empty;
    }
}
