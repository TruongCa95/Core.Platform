using System.Text.Json;
using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalShadowRecorder : IApprovalShadowRecorder
    {
        private const int MaxJson = 4000;
        private const int MaxUnits = 400;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalModeResolver _modes;
        private readonly IApprovalBindingSelector _bindings;
        private readonly IApproverResolver _resolver;

        public ApprovalShadowRecorder(IUnitOfWork unitOfWork, IApprovalModeResolver modes, IApprovalBindingSelector bindings, IApproverResolver resolver)
        {
            _unitOfWork = unitOfWork;
            _modes = modes;
            _bindings = bindings;
            _resolver = resolver;
        }

        public async Task<bool> RecordAsync(string processType, ApprovalSubject subject, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            var unitIds = subject.InvolvedUnits.Select(u => u.OrgUnitId).Distinct().ToList();
            if (await _modes.GetModeAsync(processType, unitIds, subject.Year, subject.Month, cancellationToken) != ApprovalMode.Shadow) return false;

            var outcome = ApprovalShadowOutcomes.WouldStart;
            Guid? versionId = null;
            string json;
            try
            {
                var binding = await _bindings.SelectAsync(processType, unitIds, cancellationToken);
                if (binding == null)
                {
                    outcome = ApprovalShadowOutcomes.NoBinding;
                    json = JsonSerializer.Serialize(new { levels = 0 });
                }
                else
                {
                    versionId = binding.Version.Id;
                    var first = binding.Levels[0];
                    var resolution = await _resolver.ResolveAsync(first, unitIds, subject.SubjectUserId, actorUserId, Array.Empty<Guid>(), cancellationToken);
                    if (resolution.NeedsAssignment) outcome = ApprovalShadowOutcomes.NeedsAssignment;
                    json = JsonSerializer.Serialize(new
                    {
                        levels = binding.Levels.Count, level = first.Order, candidates = resolution.Candidates, reason = resolution.NeedsAssignmentReason,
                        excluded = resolution.Excluded.Select(e => new { user = e.UserId, reason = e.Reason })
                    });
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Shadow must never break the legacy submit: the failure is the evidence.
                outcome = ApprovalShadowOutcomes.Error;
                json = JsonSerializer.Serialize(new { error = ex.GetType().Name });
            }

            var units = string.Join(',', unitIds);
            await _unitOfWork.ApprovalShadowRuns.AddAsync(new ApprovalShadowRun
            {
                ProcessType = processType, BusinessKey = Cut(subject.BusinessKey, 120), Year = subject.Year, Month = subject.Month, DefinitionVersionId = versionId,
                UnitIds = Cut(units, MaxUnits), Outcome = outcome, ResolutionJson = Cut(json, MaxJson), OccurredAt = DateTime.UtcNow
            });
            return true;
        }

        private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;
    }
}
