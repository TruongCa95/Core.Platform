using System.Data;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Authorization;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalRuntime : IApprovalRuntime
    {
        private const int MaxReason = 500;
        private const int MaxManualUnits = 20;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalBindingSelector _bindings;
        private readonly IApprovalModeResolver _modes;
        private readonly ApprovalProcessRegistry _registry;
        private readonly IApprovalTaskFactory _tasks;
        private readonly IApprovalEligibility _eligibility;
        private readonly IApprovalNotifier _notifier;
        private readonly IApprovalAuditLog _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public ApprovalRuntime(IUnitOfWork unitOfWork, IApprovalBindingSelector bindings, IApprovalModeResolver modes, ApprovalProcessRegistry registry,
            IApprovalTaskFactory tasks, IApprovalEligibility eligibility, IApprovalNotifier notifier, IApprovalAuditLog audit, ICurrentUserService currentUser,
            IPermissionService permissions, IUserDirectory directory, ITenantContext tenant)
        {
            _unitOfWork = unitOfWork;
            _bindings = bindings;
            _modes = modes;
            _registry = registry;
            _tasks = tasks;
            _eligibility = eligibility;
            _notifier = notifier;
            _audit = audit;
            _currentUser = currentUser;
            _permissions = permissions;
            _directory = directory;
            _tenant = tenant;
        }

        private sealed record State(ApprovalInstance Instance, List<ApprovalInstanceUnit> Units, ApprovalDefinitionVersion Version, List<ApprovalLevel> Levels, List<ApprovalTask> Tasks)
        {
            public IReadOnlyList<Guid> UnitIds => Units.Select(u => u.OrgUnitId).ToList();

            public ApprovalTask? Open => Tasks.FirstOrDefault(t => t.Status is ApprovalTaskStatus.Pending or ApprovalTaskStatus.NeedsAssignment);

            public ApprovalLevel LevelOf(ApprovalTask task) => Levels.First(l => l.Order == task.LevelOrder);
        }

        // ---- Start -------------------------------------------------------------------------------------------------------------

        public async Task<ApprovalStartResult> StartAsync(ApprovalSubmitContext context, string idempotencyKey, CancellationToken cancellationToken = default)
        {
            var key = Cut("S:" + idempotencyKey, 80);
            var existing = await FindActionAsync(key, cancellationToken);
            if (existing != null)
            {
                var again = await _unitOfWork.ApprovalInstances.GetAll().FirstAsync(i => i.Id == existing.InstanceId, cancellationToken);
                return new ApprovalStartResult(again.Id, again.Status, again.AttemptNo, again.DefinitionVersionId, AlreadyStarted: true);
            }

            var adapter = _registry.IsRunnable(context.ProcessType) ? _registry.FindAdapter(context.ProcessType)! : throw new ArgumentException(ApprovalMessages.ProcessNotRegistered);
            var subject = await adapter.ValidateSubmissionAsync(context, cancellationToken);
            var unitIds = subject.InvolvedUnits.Select(u => u.OrgUnitId).Distinct().ToList();

            if (await _modes.GetModeAsync(context.ProcessType, unitIds, subject.Year, subject.Month, cancellationToken) != ApprovalMode.Enforce)
                throw new DuplicateNameException(ApprovalMessages.NotEnabled);

            var activeKey = Cut($"{context.ProcessType}|{subject.BusinessKey}", 200);
            if (await _unitOfWork.ApprovalInstances.GetAll().AnyAsync(i => i.ActiveKey == activeKey, cancellationToken))
                throw new DuplicateNameException(ApprovalMessages.AlreadyActive);

            var binding = await _bindings.SelectAsync(context.ProcessType, unitIds, cancellationToken) ?? throw new DuplicateNameException(ApprovalMessages.NoPublishedBinding);
            EnsureSubmissionPolicy(binding.Version, context);

            var snapshot = await adapter.BuildSafeSnapshotAsync(subject, cancellationToken);
            var previous = await _unitOfWork.ApprovalInstances.GetAll()
                .Where(i => i.ProcessType == context.ProcessType && i.BusinessKey == subject.BusinessKey)
                .OrderByDescending(i => i.AttemptNo).FirstOrDefaultAsync(cancellationToken);

            var instance = new ApprovalInstance
            {
                ProcessType = context.ProcessType, BusinessKey = subject.BusinessKey, AttemptNo = (previous?.AttemptNo ?? 0) + 1, PreviousInstanceId = previous?.Id,
                ActiveKey = activeKey, Status = ApprovalInstanceStatus.InProgress, SubjectUserId = subject.SubjectUserId, SubjectEmployeeId = subject.SubjectEmployeeId,
                SubmittedByUserId = context.ActorUserId, SubmittedOnBehalf = context.OnBehalf, OnBehalfReasonCode = context.OnBehalf ? context.OnBehalfReasonCode : null,
                OnBehalfNote = context.OnBehalf ? CutOrNull(context.OnBehalfNote?.Trim(), 500) : null, SubmittedAt = DateTime.UtcNow, Year = subject.Year, Month = subject.Month,
                OrgUnitId = unitIds.Count == 1 ? unitIds[0] : null, UnitCount = unitIds.Count, DefinitionVersionId = binding.Version.Id,
                SnapshotJson = ApprovalSnapshotJson.Write(subject, snapshot), SnapshotRevision = Cut(snapshot.Revision, 64)
            };
            await _unitOfWork.ApprovalInstances.AddAsync(instance);
            await _unitOfWork.ApprovalInstanceUnits.AddRangeAsync(subject.InvolvedUnits.GroupBy(u => u.OrgUnitId)
                .Select(g => new ApprovalInstanceUnit { InstanceId = instance.Id, OrgUnitId = g.Key, Source = g.First().Source }));

            await AddActionAsync(instance, null, ApprovalActionKind.Submitted, context.ActorUserId, null, ApprovalInstanceStatus.InProgress, context.OnBehalfNote, key);
            await _tasks.CreateAsync(instance, binding.Levels[0], unitIds, Array.Empty<Guid>(), context.ActorUserId, cancellationToken);
            await _audit.RecordInstanceAsync(instance, ApprovalAuditActions.Submitted, binding.Levels[0].Label, null, ApprovalInstanceStatus.InProgress,
                context.OnBehalf ? context.OnBehalfNote : null, cancellationToken);
            if (context.OnBehalf) await _notifier.NotifySubmittedOnBehalfAsync(instance, cancellationToken);
            return new ApprovalStartResult(instance.Id, instance.Status, instance.AttemptNo, instance.DefinitionVersionId);
        }

        private static void EnsureSubmissionPolicy(ApprovalDefinitionVersion version, ApprovalSubmitContext context)
        {
            if (!context.OnBehalf)
            {
                if (!version.AllowSelfSubmit) throw new ArgumentException(ApprovalMessages.SelfSubmitNotAllowed);
                return;
            }
            if (!version.AllowOnBehalf) throw new ArgumentException(ApprovalMessages.OnBehalfNotAllowed);
            if (context.SubjectUserId is not { } subject || subject == context.ActorUserId) throw new OperationNotAllowedException(ApprovalMessages.OnBehalfNeedsSubject);
            if (string.IsNullOrWhiteSpace(context.OnBehalfReasonCode) || !ApprovalLists.Split(version.OnBehalfReasonCodes).Contains(context.OnBehalfReasonCode, StringComparer.Ordinal))
                throw new ArgumentException(ApprovalMessages.OnBehalfReasonInvalid);
            if (version.OnBehalfRequiresNote && string.IsNullOrWhiteSpace(context.OnBehalfNote)) throw new ArgumentException(ApprovalMessages.OnBehalfNoteRequired);
        }

        // ---- Approve / reject --------------------------------------------------------------------------------------------------

        public Task<ApprovalRuntimeResult> ApproveAsync(Guid taskId, int taskVersion, string clientKey, CancellationToken cancellationToken = default) =>
            DecideAsync(true, taskId, taskVersion, clientKey, null, cancellationToken);

        public Task<ApprovalRuntimeResult> RejectAsync(Guid taskId, int taskVersion, string clientKey, string reason, CancellationToken cancellationToken = default) =>
            DecideAsync(false, taskId, taskVersion, clientKey, reason, cancellationToken);

        private async Task<ApprovalRuntimeResult> DecideAsync(bool approve, Guid taskId, int taskVersion, string clientKey, string? reason, CancellationToken cancellationToken)
        {
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId ?? throw new OperationNotAllowedException();
            var key = Cut($"{(approve ? "A" : "R")}:{taskId:N}:{clientKey}", 80);
            var replay = await FindActionAsync(key, cancellationToken);
            if (replay != null) return await ReplayAsync(replay, cancellationToken);

            var task = await _unitOfWork.ApprovalTasks.GetListByCondition(t => t.Id == taskId).FirstOrDefaultAsync(cancellationToken)
                       ?? throw new KeyNotFoundException(ApprovalMessages.TaskNotFound);
            var s = await LoadAsync(task.InstanceId, cancellationToken);
            var level = s.LevelOf(task);
            if (s.Instance.Status != ApprovalInstanceStatus.InProgress || task.Status != ApprovalTaskStatus.Pending) throw new DuplicateNameException(ApprovalMessages.TaskNotOpen);
            if (task.Version != taskVersion) throw new DuplicateNameException(ApprovalMessages.StaleTask);

            var candidate = await _unitOfWork.ApprovalTaskCandidates.GetListByCondition(c => c.TaskId == task.Id && c.UserId == actor && c.IsCurrent)
                .FirstOrDefaultAsync(cancellationToken);
            if (candidate == null) throw new OperationNotAllowedException(ApprovalMessages.NotACandidate);
            await EnsureActorInScopeAsync(level, s.UnitIds, cancellationToken);

            // Action-time revalidation against the live directory and matrix (doc 02 §3.3): the persisted candidate is not enough.
            var earlier = await ApproversAsync(s.Instance.Id, cancellationToken);
            var scopeUnits = ApprovalScope.Units(level, s.UnitIds);
            string? refusal;
            if (scopeUnits == null) refusal = ApprovalNeedsAssignmentReasons.UnitUnresolved;
            else
            {
                refusal = ApprovalSeparationOfDuties.Check(actor, s.Instance.SubjectUserId, s.Instance.SubmittedByUserId, earlier);
                if (refusal == null && !await _eligibility.IsEligibleAsync(actor, scopeUnits, ApprovalScope.IncludeAdministrators(level), cancellationToken))
                    refusal = ApprovalExclusionReasons.NotEligible;
            }
            if (refusal != null) return await RevokeCandidateAsync(s, task, candidate, refusal, cancellationToken);

            var adapter = AdapterOf(s.Instance);
            if (approve)
            {
                var current = await adapter.BuildSafeSnapshotAsync(SubjectOf(s), cancellationToken);
                if (!string.Equals(current.Revision, s.Instance.SnapshotRevision, StringComparison.Ordinal)) throw new DuplicateNameException(ApprovalMessages.StaleRevision);
            }
            else if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException(ApprovalMessages.ReasonRequired);

            var from = s.Instance.Status;
            await CloseOtherCandidatesAsync(task, actor, cancellationToken);
            task.Status = approve ? ApprovalTaskStatus.Approved : ApprovalTaskStatus.Rejected;
            task.Version++;
            task.UpdatedDate = DateTime.UtcNow;
            await AddActionAsync(s.Instance, task, approve ? ApprovalActionKind.Approved : ApprovalActionKind.Rejected, actor, from, null, reason?.Trim(), key);

            if (!approve)
            {
                var why = reason!.Trim();
                Terminate(s.Instance, ApprovalInstanceStatus.Rejected);
                await adapter.HandleRejectedAsync(Outcome(s, actor, why, false), cancellationToken);
                await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.Rejected, task.LevelLabel, from, ApprovalInstanceStatus.Rejected, why, cancellationToken);
                await _notifier.NotifyRejectedAsync(s.Instance, task.LevelLabel, why, actor, cancellationToken);
                return new ApprovalRuntimeResult(Result(s.Instance));
            }

            var next = s.Levels.FirstOrDefault(l => l.Order == task.LevelOrder + 1);
            if (next != null)
            {
                var approvers = earlier.Append(actor).Distinct().ToList();
                var created = await _tasks.CreateAsync(s.Instance, next, s.UnitIds, approvers, actor, cancellationToken);
                Touch(s.Instance);
                await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.Approved, task.LevelLabel, from, s.Instance.Status, null, cancellationToken);
                var advanced = Result(s.Instance);
                advanced.NextTaskId = created.Id;
                advanced.NextTaskStatus = created.Status;
                return new ApprovalRuntimeResult(advanced);
            }

            await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.Approved, task.LevelLabel, from, from, null, cancellationToken);
            var failure = await TryApplyAsync(s, adapter, actor, task, cancellationToken);
            var result = Result(s.Instance);
            result.ApplyFailureReason = failure;
            return new ApprovalRuntimeResult(result);
        }

        /// <summary>A candidate who no longer passes the live checks loses access; the change is saved and the request is refused.</summary>
        private async Task<ApprovalRuntimeResult> RevokeCandidateAsync(State s, ApprovalTask task, ApprovalTaskCandidate candidate, string reason, CancellationToken cancellationToken)
        {
            candidate.IsCurrent = false;
            candidate.RemovedAt = DateTime.UtcNow;
            candidate.RemovedReason = reason;
            var remaining = await _unitOfWork.ApprovalTaskCandidates.GetAll().CountAsync(c => c.TaskId == task.Id && c.IsCurrent && c.Id != candidate.Id, cancellationToken);
            if (remaining == 0)
            {
                var from = s.Instance.Status;
                task.Status = ApprovalTaskStatus.NeedsAssignment;
                task.NeedsAssignmentReason = ApprovalNeedsAssignmentReasons.AssigneeInactive;
                task.AssigneeUserId = null;
                task.Version++;
                s.Instance.Status = ApprovalInstanceStatus.NeedsAssignment;
                Touch(s.Instance);
                await AddActionAsync(s.Instance, task, ApprovalActionKind.Blocked, null, from, ApprovalInstanceStatus.NeedsAssignment, ApprovalNeedsAssignmentReasons.AssigneeInactive, "B:" + Guid.NewGuid().ToString("N"));
                await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.Blocked, task.LevelLabel, from, ApprovalInstanceStatus.NeedsAssignment, ApprovalNeedsAssignmentReasons.AssigneeInactive, cancellationToken);
                await _notifier.NotifyNeedsAssignmentAsync(s.Instance, task, cancellationToken);
            }
            return new ApprovalRuntimeResult(Result(s.Instance), new OperationNotAllowedException(ApprovalMessages.NotEligibleNow));
        }

        // ---- Assign / units ----------------------------------------------------------------------------------------------------

        public async Task<ApprovalRuntimeResult> AssignAsync(Guid taskId, int taskVersion, Guid userId, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException(ApprovalMessages.ReasonRequired);
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId ?? throw new OperationNotAllowedException();
            if (userId == actor) throw new OperationNotAllowedException(ApprovalMessages.CannotAssignSelf);

            var task = await _unitOfWork.ApprovalTasks.GetListByCondition(t => t.Id == taskId).FirstOrDefaultAsync(cancellationToken)
                       ?? throw new KeyNotFoundException(ApprovalMessages.TaskNotFound);
            var s = await LoadAsync(task.InstanceId, cancellationToken);
            if (s.Instance.Status is not (ApprovalInstanceStatus.InProgress or ApprovalInstanceStatus.NeedsAssignment)
                || task.Status is not (ApprovalTaskStatus.Pending or ApprovalTaskStatus.NeedsAssignment)) throw new DuplicateNameException(ApprovalMessages.TaskNotOpen);
            if (task.Version != taskVersion) throw new DuplicateNameException(ApprovalMessages.StaleTask);

            var level = s.LevelOf(task);
            var scopeUnits = ApprovalScope.Units(level, s.UnitIds) ?? throw new ArgumentException(ApprovalMessages.UnitsUnresolvedAssign);
            // TASK_MANAGE does not bypass business authorization: the full eligibility check applies to the named person.
            if (!await _eligibility.IsEligibleAsync(userId, scopeUnits, ApprovalScope.IncludeAdministrators(level), cancellationToken))
                throw new OperationNotAllowedException(ApprovalMessages.AssigneeNotEligible);
            var approvers = await ApproversAsync(s.Instance.Id, cancellationToken);
            if (ApprovalSeparationOfDuties.Check(userId, s.Instance.SubjectUserId, s.Instance.SubmittedByUserId, approvers) != null)
                throw new OperationNotAllowedException(ApprovalMessages.AssigneeSeparation);

            var from = s.Instance.Status;
            var now = DateTime.UtcNow;
            var why = Cut(reason.Trim(), MaxReason);
            var current = await _unitOfWork.ApprovalTaskCandidates.GetListByCondition(c => c.TaskId == task.Id && c.IsCurrent).ToListAsync(cancellationToken);
            foreach (var old in current.Where(c => c.UserId != userId))
            {
                old.IsCurrent = false;
                old.RemovedAt = now;
                old.RemovedByUserId = actor;
                old.RemovedReason = why;
            }
            var candidates = current.Where(c => c.UserId == userId).ToList();
            if (candidates.Count == 0)
            {
                // The pool grows only by the named person.
                var added = new ApprovalTaskCandidate { TaskId = task.Id, UserId = userId, IsCurrent = true, AddedAt = now, AddedByUserId = actor, AddReason = why };
                await _unitOfWork.ApprovalTaskCandidates.AddAsync(added);
                candidates.Add(added);
            }

            task.Status = ApprovalTaskStatus.Pending;
            task.NeedsAssignmentReason = null;
            task.AssigneeUserId = userId;
            task.Version++;
            task.UpdatedDate = now;
            s.Instance.Status = ApprovalInstanceStatus.InProgress;
            Touch(s.Instance);
            await AddActionAsync(s.Instance, task, ApprovalActionKind.Assigned, actor, from, ApprovalInstanceStatus.InProgress, why, "G:" + Guid.NewGuid().ToString("N"));
            await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.Assigned, task.LevelLabel, from, ApprovalInstanceStatus.InProgress, why, cancellationToken);
            // Only the named person is told; the people who lost the task get no notice.
            await _notifier.NotifyTaskAssignedAsync(s.Instance, task, candidates, actor, cancellationToken);

            var result = Result(s.Instance);
            result.NextTaskId = task.Id;
            result.NextTaskStatus = task.Status;
            return new ApprovalRuntimeResult(result);
        }

        public async Task<ApprovalRuntimeResult> SetUnitsAsync(Guid instanceId, int instanceVersion, IReadOnlyList<Guid> orgUnitIds, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException(ApprovalMessages.ReasonRequired);
            var units = orgUnitIds.Distinct().ToList();
            if (units.Count == 0 || units.Count > MaxManualUnits) throw new ArgumentException(string.Format(ApprovalMessages.UnitsCount, MaxManualUnits));
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId ?? throw new OperationNotAllowedException();

            var s = await LoadAsync(instanceId, cancellationToken);
            if (s.Instance.Status is not (ApprovalInstanceStatus.InProgress or ApprovalInstanceStatus.NeedsAssignment)) throw new DuplicateNameException(ApprovalMessages.InstanceNotActive);
            if (s.Instance.Version != instanceVersion) throw new DuplicateNameException(ApprovalMessages.StaleInstance);

            var known = (await _directory.GetOrgUnitsAsync(TenantId, cancellationToken)).ToDictionary(u => u.Id);
            if (units.Any(u => !known.TryGetValue(u, out var unit) || !unit.IsActive || !unit.CanOwnData)) throw new ArgumentException(SharedMessages.OrgUnitUnusable);

            var from = s.Instance.Status;
            var why = Cut(reason.Trim(), MaxReason);
            var keep = s.Units.Where(u => units.Contains(u.OrgUnitId)).ToList();
            var drop = s.Units.Where(u => !units.Contains(u.OrgUnitId)).Select(u => u.Id).ToList();
            if (drop.Count > 0) await _unitOfWork.ApprovalInstanceUnits.DeleteByIdsAsync(drop);
            foreach (var row in keep)
            {
                row.Source = ApprovalUnitSource.Manual;
                row.SetByUserId = actor;
                row.Reason = why;
            }
            var have = keep.Select(u => u.OrgUnitId).ToHashSet();
            var fresh = units.Where(u => !have.Contains(u)).Select(u => new ApprovalInstanceUnit
            {
                InstanceId = s.Instance.Id, OrgUnitId = u, Source = ApprovalUnitSource.Manual, SetByUserId = actor, Reason = why
            }).ToList();
            if (fresh.Count > 0) await _unitOfWork.ApprovalInstanceUnits.AddRangeAsync(fresh);

            s.Instance.OrgUnitId = units.Count == 1 ? units[0] : null;
            s.Instance.UnitCount = units.Count;
            Touch(s.Instance);

            var open = s.Open;
            Guid? nextTask = null;
            ApprovalTaskStatus? nextStatus = null;
            if (open != null)
            {
                var approvers = await ApproversAsync(s.Instance.Id, cancellationToken);
                await _tasks.ResolveAgainAsync(s.Instance, open, s.LevelOf(open), units, approvers, actor, ApprovalMessages.UnitsChangedRemoved, cancellationToken);
                nextTask = open.Id;
                nextStatus = open.Status;
            }
            await AddActionAsync(s.Instance, open, ApprovalActionKind.UnitsSet, actor, from, s.Instance.Status, why, "U:" + Guid.NewGuid().ToString("N"));
            await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.UnitsSet, open?.LevelLabel ?? string.Empty, from, s.Instance.Status, why, cancellationToken);

            var result = Result(s.Instance);
            result.NextTaskId = nextTask;
            result.NextTaskStatus = nextStatus;
            return new ApprovalRuntimeResult(result);
        }

        // ---- Apply retry / reject back / cancel --------------------------------------------------------------------------------

        public async Task<ApprovalRuntimeResult> RetryApplyAsync(Guid instanceId, int instanceVersion, CancellationToken cancellationToken = default)
        {
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId ?? throw new OperationNotAllowedException();
            var s = await LoadAsync(instanceId, cancellationToken);
            if (s.Instance.Status != ApprovalInstanceStatus.ApplyFailed) throw new DuplicateNameException(ApprovalMessages.NotApplyFailed);
            if (s.Instance.Version != instanceVersion) throw new DuplicateNameException(ApprovalMessages.StaleInstance);
            var last = s.Tasks.OrderByDescending(t => t.LevelOrder).First();
            var failure = await TryApplyAsync(s, AdapterOf(s.Instance), actor, last, cancellationToken);
            var result = Result(s.Instance);
            result.ApplyFailureReason = failure;
            return new ApprovalRuntimeResult(result);
        }

        public async Task<ApprovalRuntimeResult> RejectBackAsync(Guid instanceId, int instanceVersion, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException(ApprovalMessages.ReasonRequired);
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId ?? throw new OperationNotAllowedException();
            var s = await LoadAsync(instanceId, cancellationToken);
            if (s.Instance.Status != ApprovalInstanceStatus.ApplyFailed) throw new DuplicateNameException(ApprovalMessages.NotApplyFailed);
            if (s.Instance.Version != instanceVersion) throw new DuplicateNameException(ApprovalMessages.StaleInstance);

            var why = Cut(reason.Trim(), MaxReason);
            var last = s.Tasks.OrderByDescending(t => t.LevelOrder).First();
            Terminate(s.Instance, ApprovalInstanceStatus.Rejected);
            await AddActionAsync(s.Instance, last, ApprovalActionKind.RejectedBack, actor, ApprovalInstanceStatus.ApplyFailed, ApprovalInstanceStatus.Rejected, why, "J:" + Guid.NewGuid().ToString("N"));
            await AdapterOf(s.Instance).HandleRejectedAsync(Outcome(s, actor, why, false), cancellationToken);
            await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.RejectedBack, last.LevelLabel, ApprovalInstanceStatus.ApplyFailed, ApprovalInstanceStatus.Rejected, why, cancellationToken);
            await _notifier.NotifyRejectedAsync(s.Instance, last.LevelLabel, why, actor, cancellationToken);
            return new ApprovalRuntimeResult(Result(s.Instance));
        }

        public async Task<ApprovalRuntimeResult> CancelAsync(Guid instanceId, int instanceVersion, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException(ApprovalMessages.ReasonRequired);
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId ?? throw new OperationNotAllowedException();
            var s = await LoadAsync(instanceId, cancellationToken);
            if (!IsActive(s.Instance.Status)) throw new DuplicateNameException(ApprovalMessages.InstanceNotActive);
            if (s.Instance.Version != instanceVersion) throw new DuplicateNameException(ApprovalMessages.StaleInstance);

            var why = Cut(reason.Trim(), MaxReason);
            await EndAsync(s, actor, why, cancellationToken);
            await AdapterOf(s.Instance).HandleRejectedAsync(Outcome(s, actor, why, true), cancellationToken);
            return new ApprovalRuntimeResult(Result(s.Instance));
        }

        public async Task<bool> CancelActiveAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default)
        {
            var activeKey = Cut($"{processType}|{businessKey}", 200);
            var instance = await _unitOfWork.ApprovalInstances.GetListByCondition(i => i.ActiveKey == activeKey).FirstOrDefaultAsync(cancellationToken);
            if (instance == null) return false;
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId;
            await EndAsync(await LoadAsync(instance.Id, cancellationToken), actor, Cut(reason.Trim(), MaxReason), cancellationToken);
            return true;
        }

        public async Task<bool> InvalidateApprovedAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default)
        {
            var instance = await _unitOfWork.ApprovalInstances.GetListByCondition(i => i.ProcessType == processType && i.BusinessKey == businessKey)
                .OrderByDescending(i => i.AttemptNo).FirstOrDefaultAsync(cancellationToken);
            if (instance == null || instance.Status != ApprovalInstanceStatus.Approved) return false;
            var actor = (await _currentUser.GetAsync(cancellationToken)).UserId;
            var why = Cut(reason.Trim(), MaxReason);
            instance.Status = ApprovalInstanceStatus.Invalidated;
            Touch(instance);
            await AddActionAsync(instance, null, ApprovalActionKind.Invalidated, actor, ApprovalInstanceStatus.Approved, ApprovalInstanceStatus.Invalidated, why, "I:" + Guid.NewGuid().ToString("N"));
            await _audit.RecordInstanceAsync(instance, ApprovalAuditActions.Invalidated, string.Empty, ApprovalInstanceStatus.Approved, ApprovalInstanceStatus.Invalidated, why, cancellationToken);
            return true;
        }

        /// <summary>Ends an active request as Cancelled: open tasks and their candidates are closed, nobody is told (doc 03 #9).</summary>
        private async Task EndAsync(State s, Guid? actor, string reason, CancellationToken cancellationToken)
        {
            var from = s.Instance.Status;
            var open = s.Tasks.Where(t => t.Status is ApprovalTaskStatus.Pending or ApprovalTaskStatus.NeedsAssignment).ToList();
            var ids = open.Select(t => t.Id).ToList();
            var candidates = await _unitOfWork.ApprovalTaskCandidates.GetListByCondition(c => ids.Contains(c.TaskId) && c.IsCurrent).ToListAsync(cancellationToken);
            var now = DateTime.UtcNow;
            foreach (var candidate in candidates)
            {
                candidate.IsCurrent = false;
                candidate.RemovedAt = now;
                candidate.RemovedByUserId = actor;
                candidate.RemovedReason = reason;
            }
            foreach (var task in open)
            {
                task.Status = ApprovalTaskStatus.Cancelled;
                task.Version++;
                task.UpdatedDate = now;
            }
            Terminate(s.Instance, ApprovalInstanceStatus.Cancelled);
            var label = open.FirstOrDefault()?.LevelLabel ?? string.Empty;
            await AddActionAsync(s.Instance, open.FirstOrDefault(), ApprovalActionKind.Cancelled, actor, from, ApprovalInstanceStatus.Cancelled, reason, "C:" + Guid.NewGuid().ToString("N"));
            await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.Cancelled, label, from, ApprovalInstanceStatus.Cancelled, reason, cancellationToken);
        }

        // ---- Final apply -------------------------------------------------------------------------------------------------------

        /// <summary>
        /// The adapter checks the business state and, if it agrees, stages the business change; a refusal is not an exception:
        /// the approval stays saved and the request goes to ApplyFailed. Returns the refusal text, or null on success.
        /// </summary>
        private async Task<string?> TryApplyAsync(State s, IApprovalBusinessAdapter adapter, Guid? actor, ApprovalTask last, CancellationToken cancellationToken)
        {
            var from = s.Instance.Status;
            var check = await adapter.ValidateBeforeCompletionAsync(SubjectOf(s), s.Instance.SnapshotRevision, cancellationToken);
            if (!check.IsOk)
            {
                var reason = Cut(string.IsNullOrWhiteSpace(check.Reason) ? ApprovalMessages.ApplyRefusedDefault : check.Reason.Trim(), MaxReason);
                if (from == ApprovalInstanceStatus.ApplyFailed)
                {
                    await AddActionAsync(s.Instance, last, ApprovalActionKind.ApplyRetried, actor, from, from, reason, "Y:" + Guid.NewGuid().ToString("N"));
                    await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.ApplyRetried, last.LevelLabel, from, from, reason, cancellationToken);
                    return reason;
                }
                s.Instance.Status = ApprovalInstanceStatus.ApplyFailed;
                Touch(s.Instance);
                await AddActionAsync(s.Instance, last, ApprovalActionKind.ApplyFailed, actor, from, ApprovalInstanceStatus.ApplyFailed, reason, "F:" + Guid.NewGuid().ToString("N"));
                await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.ApplyFailed, last.LevelLabel, from, ApprovalInstanceStatus.ApplyFailed, reason, cancellationToken);
                await _notifier.NotifyApplyFailedAsync(s.Instance, reason, cancellationToken);
                return reason;
            }

            Terminate(s.Instance, ApprovalInstanceStatus.Approved);
            await adapter.HandleApprovedAsync(Outcome(s, actor, null, false), cancellationToken);
            await AddActionAsync(s.Instance, last, ApprovalActionKind.ApplySucceeded, actor, from, ApprovalInstanceStatus.Approved, null, "Z:" + Guid.NewGuid().ToString("N"));
            await _audit.RecordInstanceAsync(s.Instance, ApprovalAuditActions.ApplySucceeded, last.LevelLabel, from, ApprovalInstanceStatus.Approved, null, cancellationToken);
            return null;
        }

        // ---- Helpers -----------------------------------------------------------------------------------------------------------

        private string TenantId => string.IsNullOrWhiteSpace(_tenant.TenantId) ? throw new ArgumentException(SharedMessages.TenantUnknown) : _tenant.TenantId;

        private static bool IsActive(ApprovalInstanceStatus status) =>
            status is ApprovalInstanceStatus.InProgress or ApprovalInstanceStatus.NeedsAssignment or ApprovalInstanceStatus.ApplyFailed;

        private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;

        private static string? CutOrNull(string? value, int max) => value is { Length: var length } && length > max ? value[..max] : value;

        private IApprovalBusinessAdapter AdapterOf(ApprovalInstance instance) =>
            _registry.IsRunnable(instance.ProcessType) ? _registry.FindAdapter(instance.ProcessType)! : throw new ArgumentException(ApprovalMessages.ProcessNotRegistered);

        private static ApprovalSubject SubjectOf(State s) => new(
            s.Instance.BusinessKey, s.Instance.SubjectUserId, s.Instance.SubjectEmployeeId, ApprovalSnapshotJson.ReadName(s.Instance.SnapshotJson),
            s.Instance.Year, s.Instance.Month, s.Units.Select(u => new ApprovalUnitRef(u.OrgUnitId, u.Source)).ToList());

        private static ApprovalOutcome Outcome(State s, Guid? actor, string? reason, bool cancelled) => new(
            s.Instance.Id, s.Instance.ProcessType, SubjectOf(s), s.Instance.AttemptNo, s.Instance.DefinitionVersionId, s.Instance.SnapshotRevision,
            s.Instance.SubmittedByUserId, actor, s.Levels.Count, s.Tasks.Where(t => t.Status == ApprovalTaskStatus.Approved).Select(t => t.LevelOrder).ToList(), reason, cancelled);

        private static ApprovalActionResult Result(ApprovalInstance instance) =>
            new() { InstanceId = instance.Id, Status = instance.Status, InstanceVersion = instance.Version };

        private static void Touch(ApprovalInstance instance)
        {
            instance.Version++;
            instance.UpdatedDate = DateTime.UtcNow;
        }

        /// <summary>The attempt ends: the active key is freed (a new attempt may start) and the version token moves.</summary>
        private static void Terminate(ApprovalInstance instance, ApprovalInstanceStatus status)
        {
            instance.Status = status;
            instance.ActiveKey = null;
            Touch(instance);
        }

        private async Task<State> LoadAsync(Guid instanceId, CancellationToken cancellationToken)
        {
            var instance = await _unitOfWork.ApprovalInstances.GetListByCondition(i => i.Id == instanceId).FirstOrDefaultAsync(cancellationToken)
                           ?? throw new KeyNotFoundException(ApprovalMessages.InstanceNotFound);
            var units = await _unitOfWork.ApprovalInstanceUnits.GetListByCondition(u => u.InstanceId == instanceId).ToListAsync(cancellationToken);
            var version = await _unitOfWork.ApprovalDefinitionVersions.GetAll().FirstAsync(v => v.Id == instance.DefinitionVersionId, cancellationToken);
            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == instance.DefinitionVersionId).OrderBy(l => l.Order).ToListAsync(cancellationToken);
            var tasks = await _unitOfWork.ApprovalTasks.GetListByCondition(t => t.InstanceId == instanceId).OrderBy(t => t.LevelOrder).ToListAsync(cancellationToken);
            return new State(instance, units, version, levels, tasks);
        }

        private async Task<IReadOnlyList<Guid>> ApproversAsync(Guid instanceId, CancellationToken cancellationToken) =>
            (await _unitOfWork.ApprovalActions.GetAll().Where(a => a.InstanceId == instanceId && a.Kind == ApprovalActionKind.Approved && a.ActorUserId != null)
                .Select(a => a.ActorUserId!.Value).ToListAsync(cancellationToken)).Distinct().ToList();

        private Task<ApprovalAction?> FindActionAsync(string key, CancellationToken cancellationToken) =>
            _unitOfWork.ApprovalActions.GetAll().FirstOrDefaultAsync(a => a.IdempotencyKey == key, cancellationToken);

        private async Task<ApprovalRuntimeResult> ReplayAsync(ApprovalAction first, CancellationToken cancellationToken)
        {
            var instance = await _unitOfWork.ApprovalInstances.GetAll().FirstAsync(i => i.Id == first.InstanceId, cancellationToken);
            var result = Result(instance);
            result.AlreadyApplied = true;
            return new ApprovalRuntimeResult(result);
        }

        private async Task CloseOtherCandidatesAsync(ApprovalTask task, Guid actor, CancellationToken cancellationToken)
        {
            var others = await _unitOfWork.ApprovalTaskCandidates.GetListByCondition(c => c.TaskId == task.Id && c.IsCurrent && c.UserId != actor).ToListAsync(cancellationToken);
            foreach (var other in others)
            {
                other.IsCurrent = false;
                other.RemovedAt = DateTime.UtcNow;
                other.RemovedReason = ApprovalMessages.ClosedByOtherCandidate;
            }
        }

        private Task AddActionAsync(ApprovalInstance instance, ApprovalTask? task, ApprovalActionKind kind, Guid? actor, ApprovalInstanceStatus? from, ApprovalInstanceStatus? to,
            string? reason, string key) =>
            _unitOfWork.ApprovalActions.AddAsync(new ApprovalAction
            {
                InstanceId = instance.Id, TaskId = task?.Id, Kind = kind, ActorUserId = actor, FromStatus = from, ToStatus = to ?? instance.Status,
                Reason = CutOrNull(reason, MaxReason), DefinitionVersionId = instance.DefinitionVersionId, IdempotencyKey = Cut(key, 80), OccurredAt = DateTime.UtcNow
            });

        /// <summary>The caller must hold TASK_ACT where the level asks: tenant-wide, or in every unit of its scope (a high-risk permission is re-confirmed per unit before the save).</summary>
        private async Task EnsureActorInScopeAsync(ApprovalLevel level, IReadOnlyList<Guid> unitIds, CancellationToken cancellationToken)
        {
            var scopeUnits = ApprovalScope.Units(level, unitIds);
            if (scopeUnits == null) throw new OperationNotAllowedException(ApprovalMessages.NotEligibleNow);
            foreach (var unit in scopeUnits) await _permissions.EnsureInScopeAsync(ApprovalAuthorizationCatalog.TaskAct, unit, cancellationToken);
        }
    }
}
