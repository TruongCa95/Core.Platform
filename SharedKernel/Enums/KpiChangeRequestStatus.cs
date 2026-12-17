namespace Domain.Enums
{
    /// <summary>Where a requested change of a class's monthly KPI is. Only an approved request changes the KPI in force.</summary>
    public enum KpiChangeRequestStatus
    {
        /// <summary>Waiting for someone holding PAYROLL.KPI_APPROVE.</summary>
        Pending = 1,

        /// <summary>Approved: the requested KPI was applied to the class's month.</summary>
        Approved = 2,

        /// <summary>Refused by the approver (with a note); the KPI in force stays as it was.</summary>
        Rejected = 3,

        /// <summary>Replaced by a newer request for the same class and month before anyone decided on it.</summary>
        Superseded = 4,
    }
}
