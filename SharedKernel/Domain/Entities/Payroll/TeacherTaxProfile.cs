namespace Domain.Entities.Payroll
{
    /// <summary>A teacher's contract type and dependants from a given month (a new version per change).</summary>
    public class TeacherTaxProfile : BaseEntity
    {
        /// <summary>The teacher's user id (auth service subject).</summary>
        public Guid TeacherId { get; set; }

        public Guid ContractTypeId { get; set; }

        public int Dependents { get; set; }

        public int EffectiveYear { get; set; }

        public int EffectiveMonth { get; set; }

        public string Note { get; set; } = string.Empty;
    }
}
