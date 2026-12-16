namespace Domain.Enums
{
    /// <summary>How a tax rule turns a teacher's monthly gross income into the tax withheld.</summary>
    public enum TaxMethod
    {
        /// <summary>Rate × gross, whatever the amount (the former fixed 2%).</summary>
        Flat = 0,

        /// <summary>Rate × gross only when gross reaches the threshold, else nothing (e.g. 10% for collaborators from 2,000,000 đ).</summary>
        Threshold = 1,

        /// <summary>Progressive brackets on gross minus the personal and dependant deductions.</summary>
        Progressive = 2
    }
}
