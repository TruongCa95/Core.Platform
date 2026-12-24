using Domain.Enums;

namespace Modules.Approval.Contracts
{
    /// <summary>
    /// Registry metadata of one approvable process. The owning module registers one per adapter in DI. Whether a
    /// process is enabled for a tenant is data (<c>ApprovalProcessSettings</c>); the registry only says what it supports.
    /// With no registered process nothing can be configured to run.
    /// </summary>
    public interface IApprovalProcess
    {
        /// <summary>Contract value, e.g. TIMESHEET.MONTH_APPROVAL.</summary>
        string ProcessType { get; }

        /// <summary>Vietnamese name shown to administrators (from the owner's messages class).</summary>
        string DisplayName { get; }

        /// <summary>The scope policies a level of this process may use.</summary>
        IReadOnlyCollection<ApprovalScopePolicy> AllowedScopePolicies { get; }

        /// <summary>Whether a unit may have its own definition besides the tenant default.</summary>
        bool AllowUnitOverride { get; }

        /// <summary>Whether a version may allow submitting on behalf of the subject.</summary>
        bool AllowOnBehalf { get; }

        /// <summary>The reason codes a proxy may give (e.g. UNAVAILABLE, OTHER).</summary>
        IReadOnlyCollection<string> OnBehalfReasonCodes { get; }
    }
}
