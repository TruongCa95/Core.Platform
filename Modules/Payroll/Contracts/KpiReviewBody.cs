namespace Modules.Payroll.Contracts
{
    /// <summary>Body of approving or rejecting a KPI change: the reviewer's note (required to reject).</summary>
    public sealed class KpiReviewBody
    {
        public string Note { get; set; } = string.Empty;
    }
}
