using Domain.Enums;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalDefinition
{
    public sealed class GetListApprovalDefinitionQueryResult
    {
        public List<ApprovalProcessResult> Processes { get; set; } = new();

        public List<DefinitionItem> Definitions { get; set; } = new();

        public sealed class DefinitionItem
        {
            public Guid Id { get; set; }

            public string ProcessType { get; set; } = string.Empty;

            public Guid? OrgUnitId { get; set; }

            public string Name { get; set; } = string.Empty;

            public Guid? PublishedVersionId { get; set; }

            public List<VersionItem> Versions { get; set; } = new();
        }

        public sealed class VersionItem
        {
            public Guid Id { get; set; }

            public int VersionNo { get; set; }

            public ApprovalVersionStatus Status { get; set; }

            public DateTime? PublishedAt { get; set; }

            public DateTime? RetiredAt { get; set; }

            public int VersionToken { get; set; }

            public int LevelCount { get; set; }
        }
    }
}
