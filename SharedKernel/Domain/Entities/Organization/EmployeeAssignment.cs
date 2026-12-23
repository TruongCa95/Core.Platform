namespace Domain.Entities.Organization
{
    /// <summary>
    /// An employee working in one position at one unit over a period (dates in Vietnam time, both ends included).
    /// A person may hold several at once (several units, or several positions); the same employee, unit and
    /// position must not overlap. Grants no permission.
    /// </summary>
    public class EmployeeAssignment : BaseEntity
    {
        public Guid EmployeeId { get; set; }

        /// <summary>A unit of the tenant (Auth service id; checked through the directory, no foreign key).</summary>
        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        public DateTime EffectiveFrom { get; set; }

        /// <summary>The last day, or null while it lasts.</summary>
        public DateTime? EffectiveTo { get; set; }

        public string? Note { get; set; }

        /// <summary>Whether the assignment holds on <paramref name="day"/>.</summary>
        public bool IsEffectiveOn(DateTime day) =>
            IsActive && EffectiveFrom.Date <= day.Date && (EffectiveTo == null || EffectiveTo.Value.Date >= day.Date);

        /// <summary>Whether the two periods share at least one day.</summary>
        public bool Overlaps(DateTime from, DateTime? to) =>
            EffectiveFrom.Date <= (to ?? DateTime.MaxValue).Date && from.Date <= (EffectiveTo ?? DateTime.MaxValue).Date;
    }
}
