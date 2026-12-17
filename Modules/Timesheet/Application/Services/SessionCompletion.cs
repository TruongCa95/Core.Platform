using Domain.Entities.TimeSheet;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// The "đã dạy xong" mark of a session. Only marked sessions are paid; a session whose day has passed without the
    /// mark is "chưa xác nhận". The teacher may mark it late, until the month is closed for them (the lock guard).
    /// </summary>
    public static class SessionCompletion
    {
        /// <summary>
        /// Sets or clears the mark. Re-saving a session that was already marked keeps its first confirmation time.
        /// </summary>
        public static void Apply(TimeSheet timesheet, bool isCompleted, string username)
        {
            if (!isCompleted)
            {
                timesheet.CompletedAt = null;
                timesheet.CompletedBy = string.Empty;
                return;
            }
            if (timesheet.CompletedAt != null) return;
            timesheet.CompletedAt = DateTime.UtcNow;
            timesheet.CompletedBy = username;
        }
    }
}
