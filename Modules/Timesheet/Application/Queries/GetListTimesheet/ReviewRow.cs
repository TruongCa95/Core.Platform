namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    /// <summary>One student's review of a session, as read for the timesheet list.</summary>
    internal sealed class ReviewRow
    {
        public Guid TimesheetId { get; set; }

        public Guid StudentId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Review { get; set; } = string.Empty;

        public decimal? Progress { get; set; }
    }
}
