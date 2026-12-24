using Domain.Enums;
using Modules.Approval.Contracts;
using Modules.Timesheet.Application.Messages;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>The registry entry of the month-closing approval: which scopes its levels may use and what a proxy may say.</summary>
    public sealed class TimesheetMonthApprovalProcess : IApprovalProcess
    {
        /// <summary>Contract value; stored in approval data, so it never changes.</summary>
        public const string Type = "TIMESHEET.MONTH_APPROVAL";

        /// <summary>The proxy reason codes (stored in approval data).</summary>
        public const string ReasonUnavailable = "UNAVAILABLE";
        public const string ReasonOther = "OTHER";

        public string ProcessType => Type;

        public string DisplayName => TimesheetMessages.ApprovalProcessName;

        public IReadOnlyCollection<ApprovalScopePolicy> AllowedScopePolicies { get; } =
            new[] { ApprovalScopePolicy.RequestUnit, ApprovalScopePolicy.SpecificUnit, ApprovalScopePolicy.Tenant };

        public bool AllowUnitOverride => true;

        public bool AllowOnBehalf => true;

        public IReadOnlyCollection<string> OnBehalfReasonCodes { get; } = new[] { ReasonUnavailable, ReasonOther };

        /// <summary>Stable key of a teacher's month: <c>TS:{teacherUserId}:{yyyy-MM}</c>.</summary>
        public static string BusinessKey(Guid teacherId, int year, int month) => $"TS:{teacherId}:{year:0000}-{month:00}";
    }
}
