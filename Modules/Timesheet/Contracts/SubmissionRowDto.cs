

namespace Modules.Timesheet.Contracts
{
    /// <summary>
    /// A teacher's submission state for the month, as the admin's closing screen lists it. PaymentStatus (Approved or
    /// Paid, null when not approved) tells the screen the month can no longer be reopened.
    /// </summary>
    public sealed record SubmissionRowDto(
        Guid TeacherId, string TeacherName, string Email, string? Status,
        DateTime? SubmittedAt, DateTime? FinalizedAt, string ResolvedBy, string? PaymentStatus);
}
