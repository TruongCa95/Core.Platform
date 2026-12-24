using Domain.Enums;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalProcessSetting
{
    public sealed class GetListApprovalProcessSettingQueryResult
    {
        public List<ApprovalProcessResult> Processes { get; set; } = new();

        public List<SettingItem> Settings { get; set; } = new();

        public sealed class SettingItem
        {
            public Guid Id { get; set; }

            public string ProcessType { get; set; } = string.Empty;

            /// <summary>Null for the tenant-wide setting.</summary>
            public Guid? OrgUnitId { get; set; }

            public ApprovalMode Mode { get; set; }

            public int? EnabledFromYear { get; set; }

            public int? EnabledFromMonth { get; set; }

            public int? EnabledToYear { get; set; }

            public int? EnabledToMonth { get; set; }

            /// <summary>Send as <c>expectedVersion</c> when changing it.</summary>
            public int Version { get; set; }
        }
    }
}
