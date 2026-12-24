using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <summary>Maps editor levels to rows and back.</summary>
    public static class ApprovalLevelMapper
    {
        public static ApprovalLevel ToEntity(ApprovalLevelDto dto, Guid versionId, int order) => new()
        {
            DefinitionVersionId = versionId, StepKey = dto.StepKey is { } key && key != Guid.Empty ? key : Guid.NewGuid(), Order = order, Label = dto.Label.Trim(),
            AssignmentMode = dto.AssignmentMode, UserIds = ApprovalLists.Join(dto.UserIds.Where(u => u != Guid.Empty)), RoleCodes = ApprovalLists.Join(dto.RoleCodes.Select(r => r.Trim()).Where(r => r.Length > 0)),
            ResolverCode = string.IsNullOrWhiteSpace(dto.ResolverCode) ? null : dto.ResolverCode.Trim(), ScopePolicy = dto.ScopePolicy,
            ScopeOrgUnitId = dto.ScopePolicy == Domain.Enums.ApprovalScopePolicy.SpecificUnit ? dto.ScopeOrgUnitId : null,
            SelectionPolicy = dto.SelectionPolicy, TieBreak = dto.TieBreak, PoolCap = dto.PoolCap
        };

        public static ApprovalLevel Copy(ApprovalLevel source, Guid versionId) => new()
        {
            DefinitionVersionId = versionId, StepKey = source.StepKey, Order = source.Order, Label = source.Label, AssignmentMode = source.AssignmentMode,
            UserIds = source.UserIds, RoleCodes = source.RoleCodes, ResolverCode = source.ResolverCode, ScopePolicy = source.ScopePolicy,
            ScopeOrgUnitId = source.ScopeOrgUnitId, SelectionPolicy = source.SelectionPolicy, TieBreak = source.TieBreak, PoolCap = source.PoolCap
        };

        public static ApprovalLevelDto ToDto(ApprovalLevel level) => new()
        {
            StepKey = level.StepKey, Label = level.Label, AssignmentMode = level.AssignmentMode, UserIds = ApprovalLists.SplitGuids(level.UserIds).ToList(),
            RoleCodes = ApprovalLists.Split(level.RoleCodes).ToList(), ResolverCode = level.ResolverCode, ScopePolicy = level.ScopePolicy,
            ScopeOrgUnitId = level.ScopeOrgUnitId, SelectionPolicy = level.SelectionPolicy, TieBreak = level.TieBreak, PoolCap = level.PoolCap
        };
    }
}
