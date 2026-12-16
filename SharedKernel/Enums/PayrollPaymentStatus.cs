namespace Domain.Enums
{
    /// <summary>
    /// Where a teacher's monthly pay is in the payment flow. A month without a payment row is still waiting for
    /// approval (its amounts are computed live from the timesheets).
    /// </summary>
    public enum PayrollPaymentStatus
    {
        /// <summary>Reviewed and approved for payment; the amounts are frozen as they were at approval.</summary>
        Approved = 1,

        /// <summary>Paid out by accounting.</summary>
        Paid = 2
    }
}
