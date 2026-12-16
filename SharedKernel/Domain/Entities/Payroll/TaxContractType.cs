namespace Domain.Entities.Payroll
{
    /// <summary>A kind of contract (collaborator, employee...) that decides which tax rule applies to a teacher.</summary>
    public class TaxContractType : BaseEntity
    {
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        /// <summary>Applies to every teacher who has no tax profile. Exactly one active type is the default.</summary>
        public bool IsDefault { get; set; }

        public int DisplayOrder { get; set; }
    }
}
