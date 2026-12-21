namespace Domain.Enums
{
    /// <summary>Where an adjustment goes: into the taxable gross (tax is computed again), or straight into the net.</summary>
    public enum PayrollAdjustmentTarget
    {
        Gross = 1,
        Net = 2,
    }
}
