using Domain.Enums;

namespace Domain.Entities.Payroll
{
    /// <summary>
    /// One version of a contract type's tax rule, applying from its month until the next version: changing a rule adds
    /// a version, so the tax of months already paid never changes.
    /// </summary>
    public class TaxRule : BaseEntity
    {
        public Guid ContractTypeId { get; set; }

        public int EffectiveYear { get; set; }

        public int EffectiveMonth { get; set; }

        public TaxMethod Method { get; set; }

        /// <summary>Flat and Threshold: the rate as a fraction (0.02 = 2%).</summary>
        public decimal Rate { get; set; }

        /// <summary>Threshold: the monthly gross from which the rate applies.</summary>
        public decimal? Threshold { get; set; }

        /// <summary>Progressive: monthly deduction for the taxpayer.</summary>
        public decimal PersonalDeduction { get; set; }

        /// <summary>Progressive: monthly deduction per dependant.</summary>
        public decimal DependentDeduction { get; set; }

        /// <summary>Progressive: JSON array of { "upTo": number|null, "rate": fraction }, in increasing order; the last has upTo null.</summary>
        public string BracketsJson { get; set; } = "[]";

        public string Note { get; set; } = string.Empty;
    }
}
