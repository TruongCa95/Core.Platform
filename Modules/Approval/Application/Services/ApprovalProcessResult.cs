using Domain.Enums;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>A registered process as the screens need it.</summary>
    public sealed class ApprovalProcessResult
    {
        public string ProcessType { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public List<ApprovalScopePolicy> AllowedScopePolicies { get; set; } = new();

        public bool AllowUnitOverride { get; set; }

        public bool AllowOnBehalf { get; set; }

        public List<string> OnBehalfReasonCodes { get; set; } = new();

        /// <summary>Codes a level of mode OrganizationalResolver may name.</summary>
        public List<string> ResolverCodes { get; set; } = new();

        public static ApprovalProcessResult From(IApprovalProcess process, IEnumerable<string> resolverCodes) => new()
        {
            ProcessType = process.ProcessType, DisplayName = process.DisplayName, AllowedScopePolicies = process.AllowedScopePolicies.ToList(),
            AllowUnitOverride = process.AllowUnitOverride, AllowOnBehalf = process.AllowOnBehalf, OnBehalfReasonCodes = process.OnBehalfReasonCodes.ToList(),
            ResolverCodes = resolverCodes.OrderBy(c => c, StringComparer.Ordinal).ToList()
        };
    }
}
