

namespace Modules.Timesheet.Contracts
{
    /// <summary>A teacher's submission state for the month, as the admin's closing screen lists it.</summary>
    public sealed record SubmissionRowDto(
        Guid TeacherId, string TeacherName, string Email, string? Status,
        DateTime? SubmittedAt, DateTime? FinalizedAt, string ResolvedBy);
}
