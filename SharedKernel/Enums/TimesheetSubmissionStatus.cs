namespace Domain.Enums
{
    /// <summary>State of one teacher's timesheet for a month, once the month has been locked.</summary>
    public enum TimesheetSubmissionStatus
    {
        /// <summary>The teacher reviewed the month and sent it to the admin.</summary>
        Submitted = 1,

        /// <summary>The admin closed the month for this teacher ("chốt công").</summary>
        Finalized = 2,

        /// <summary>The admin let the teacher edit a locked month again; it has to be submitted again.</summary>
        Reopened = 3
    }
}
