# 02 — V1 architecture (proposal)

Status: **decisions applied (2026-12-24); awaiting final architecture approval.** Labels are V / A / U as in doc 01. Decisions **D-n** are recorded in `08-open-decisions.md`; the implementation plan is in `09-implementation-plan.md`.

## 1. Conflicts with current business rules (V; STOP items)

The spec says to document conflicts and stop rather than reinterpret. These are the conflicts found. None is resolved by this design; each has a decision in doc 08.

| # | Conflict | Evidence | Why it matters | Decision |
|---|---|---|---|---|
| **K1** | Payroll may approve pay for a **Submitted** month, not only a Finalized one | `Core:Modules/Payroll/Application/Services/PayrollPayments.cs: IsReadyForApproval` | While a month is in the approval chain (Submitted), an accountant can approve and pay it, so the chain is bypassed. A later rejection must reopen the month, but `ReopenTimesheetMonthCommandHandler` refuses once a payment exists, so the rejection deadlocks. | D8, D12 |
| **K2** | Legacy Finalize/Reopen work on **any** state, tenant-wide, by `FINALIZE`/`REOPEN` holders | `FinalizeTimesheetMonthCommandHandler.Handle`, `ReopenTimesheetMonthCommandHandler.Handle` | An admin can finalize a month mid-chain, giving two paths on one record. | D7, D8 |
| **K3** | A teacher-month has **no center**; a teacher can teach in several centers | `TimesheetSubmission` has no OrgUnitId; centers come from `ClassRooms.OrgUnitId` | "Level 1 = Manager of the request's center" needs one authoritative center. | D16 |
| **K4** | The Timesheet subject is a **user id**; people without a login cannot own a timesheet month | `TimesheetSubmission.TeacherId`, `ClassRoom.TeacherId` | The "no account → proxy submit" case cannot occur for `TIMESHEET.MONTH_APPROVAL` today. It belongs to the future staff-attendance process (roadmap Phase 3). | D5 |
| **K5** | No employee → manager relationship exists | `Employee`, `EmployeeAssignment`, `Position` have none | `ORGANIZATIONAL_RESOLVER` has no verified relationship except the unit tree. | D17 |
| **K6** | The auth service cannot list **holders of a role in a unit**; `?roles=` ignores unit roles and locked users | `Auth:...authz/DirectoryService.usersWithRoles`; `IUserDirectory.GetByRolesAsync` | `SCOPED_ROLE` (for example "MANAGER in Center A") cannot be resolved correctly without a new auth endpoint. | D18 |
| **K7** | `TIMESHEET_SUBMITTED` goes to **every** `FINALIZE` holder tenant-wide | `SubmitTimesheetMonthCommandHandler` | This contradicts "only the exact task recipients are notified" for months under approval. | D11 |
| **K8** | Finalize is high-risk and needs `TIMESHEET.FINALIZE`; the final approver (for example a Director) may not hold it | catalog | It is unclear whether chain completion may finalize on the approvers' authority. | D10 |
| **K9** | Notifications have no dedupe key, and email is on by default | `AppNotification`, `NotificationMessage.SendEmail = true` | Retries could duplicate notices. Email for every task may be noisy. | D11 |
| **K10** | There is no submission deadline: `LockAt` locks editing, and submitting is allowed afterwards | `TimesheetLockRules.CanSubmit` | "Unavailable at cutoff" has no verified meaning, and there is no attendance or leave data. | D6 |
| **K11** | There is no feature-flag mechanism | doc 01 §5 | The rollout needs a per-tenant (and optionally per-center) switch. | D19 |

## 2. Placement

One new module in Core: **`Modules/Approval`**, following the existing module layout:
- `Api/`
- `Application/{Commands,Queries,Validators,Services,EventHandlers,Messages}`
- `Authorization/ApprovalAuthorizationCatalog.cs`
- `Contracts/`
- `Infrastructure/ApprovalModule.cs`

The adapter lives in **Timesheet**, which owns the business rules: `Modules/Timesheet/Application/Services/TimesheetMonthApprovalAdapter.cs`.

Module graph change (requires updating the allowed graph in `ModuleBoundaryTests`):
- **Timesheet → Approval** (Timesheet uses `Modules.Approval.Contracts`).
- **Approval references no module.** Like Notification, it uses only BuildingBlocks: `IUserDirectory`, `IAuditTrail`, `INotificationService`, `IPermissionService`.
- This follows guide rule 4. The *consumer* of business behavior (the Approval runtime) declares the port `IApprovalBusinessAdapter` in `Approval.Contracts`, the *owner* (Timesheet) implements it in `Application/Services/`, and registers it in `AddTimesheetModule()`.

No change is needed in Auth for the core engine. One optional Auth endpoint is needed only if D18 chooses role-in-unit resolution. No other module changes.

## 3. Four boundaries

```text
                  ┌──────────────────────── Modules/Approval ────────────────────────┐
 Admin UI ──────▶ │ ApprovalDefinition   process registry · definitions · versions ·  │
                  │                      bindings · levels · submission policy        │
 Timesheet ─────▶ │ ApprovalRuntime      instance · attempt · task · action ·         │
 (adapter calls   │                      reject/resubmit · concurrency · idempotency  │
  IApprovalRequests)                                                                  │
                  │ ApproverResolver     SPECIFIC_USER · SCOPED_ROLE · ORG_RESOLVER · │
                  │                      eligibility · SoD · NeedsAssignment ·        │
                  │                      exact recipient set                          │
                  └──────────────┬───────────────────────────────────────────────────┘
                                 │ IApprovalBusinessAdapter (port, Approval.Contracts)
                                 ▼
                  Modules/Timesheet  TimesheetMonthApprovalAdapter → existing domain ops
```

### 3.1 ApprovalDefinition
- **Process registry (code, not data).** `IApprovalProcess` is registered per adapter in DI. It carries:
  - `ProcessType` (`"TIMESHEET.MONTH_APPROVAL"`)
  - the allowed scope policies
  - whether a center override is allowed
  - which submission-policy options apply
  The process type string is a contract value, so hard-coding it is allowed by the guide. Whether a process is **enabled** per tenant is data (D19).
- **Definition** = (tenant, processType, binding scope: tenant default or one OrgUnit).
- **Version**: `Draft` → `Published` → `Retired`.
  - A published version is immutable.
  - At most one is Published per definition; publishing a new one retires the old.
  - Instances pin `DefinitionVersionId`.
- **Level**: ordered, with a stable `StepKey` (a Guid kept across versions when copied). Fields:
  - `Label`, `AssignmentMode`, scope policy, selection policy
  - configured user ids, role ids, or resolver code
  - `Required` (always true in V1; no optional or parallel steps)
- **Submission policy** (per version): `AllowSelf` (true), `AllowOnBehalf` (default false), allowed on-behalf reason codes, whether free text is required.
- **Binding selection**, done once at submit time, server-side, from the adapter's **involved units** (D16, doc 08 §2.3):
  1. Exactly one involved unit with a Published override → that override.
  2. Otherwise (several units, no override, or the unit not yet resolved) → the Published tenant default.
  3. No published binding → **refuse the submission with a configuration error** (409, no instance, no auto-approve). In Enforce the legacy submit is refused too, so the teacher sees why.
- The effective mode is the lowest across the involved units (D19). Publishing never changes the mode.
- **Publish-time validation** (server):
  - at least one level
  - every role id exists in `IUserDirectory.GetRolesAsync`
  - every user id is a user of the tenant and holds `APPROVAL.TASK_ACT` in the level's scope
  - SPECIFIC_UNIT scopes are active units (`GetOrgUnitsAsync`)
  - resolver codes are registered
  - no duplicate `StepKey` and no gaps in `Order`
  - a simulation over chosen sample subjects (doc 05 §4) resolves ≥1 eligible approver per level, or the admin must acknowledge each warning before publishing
  - no level whose only candidate is structurally the submitter (for example SPECIFIC_USER = a user who is also the only subject). Error.

### 3.2 ApprovalRuntime
- **Instance = one submission attempt** (`ProcessType` + `BusinessKey` + `AttemptNo`, e.g. `TS:{teacherUserId}:{yyyy-MM}` #2). This is final after the doc 04 review: the attempt is merged into the instance. The current-active guard is a unique `ActiveKey` (doc 04).
- Resubmitting after a reject, a cancel or an invalidation creates a **new instance row** (`AttemptNo` + 1, `PreviousInstanceId`) that **restarts at Level 1** (D13). Earlier rows and their actions are immutable.
- **Task**: one per (attempt, level) at a time, carrying the persisted candidate set (the exact recipients).
- **Action**: an append-only row for every transition (submit, approve, reject, reassign, block, cancel, apply-ok, apply-failed).
- Concurrency:
  - each mutable row (Instance, Task) has an `int Version` concurrency token, as in `WorkScheduleRule`
  - each action command carries the `TaskVersion` the client saw; a stale one gets 409
  - `ApprovalActions.IdempotencyKey` is unique, so a retry with the same key returns the first result
  - two concurrent approvals of one task: one wins, the other gets 409. The level never advances twice.
- **Transaction**: an approval action, its audit line, its notices and, on the final level, the adapter's business transition **are saved in one `CompleteAsync`**. This works because it is one database and one unit of work; it is the platform's existing pattern, and no outbox exists or is needed.
  - The non-atomic case is handled as follows. `ValidateBeforeCompletion` refusing (stale revision, payment already exists, month reopened) is a business outcome, not an exception. The final approval is saved, and the instance goes to **`ApplyFailed`** with a reason; Timesheet is unchanged. An authorized user then retries (`ApplyRetry`) or rejects back to the teacher.
  - An infrastructure exception rolls everything back, and the user retries with the same idempotency key.
  - Timesheet is reported finalized only when the business transition saved (`ApplySucceeded`).
- No background jobs in V1. Re-resolution happens on events and actions: on reassign, on retry, and on a "re-resolve" admin action.

### 3.3 ApproverResolver
Input: the pinned level, the authoritative request context (tenant from the token, request unit and subject from the adapter, never from the client), and the attempt's submitter.

Output: a **candidate set** (user ids), a selection result (`Assigned` user, `Pool`, or `NeedsAssignment` + reason), and a resolution snapshot (mode, scope unit, roles, strategy, candidates and the reason each was excluded, as ids and reason codes only).

| Mode | Resolution | Notes |
|---|---|---|
| `SPECIFIC_USER` | configured user ids ∩ eligible | Eligible = holds `APPROVAL.TASK_ACT` in the scope unit (`GetByPermissionAsync(tenant, TaskAct, includeAdministrators:false, scopeUnit)`). That check also implies the user is active and unlocked. |
| `SCOPED_ROLE` | users holding role R **in the scope unit or an ancestor**, ∩ eligible | Needs a role-in-unit lookup (K6, D18). Fallback without an Auth change: permission-only pools (`APPROVAL.TASK_ACT` holders in the unit), which the admin narrows with SPECIFIC_USER. |
| `ORGANIZATIONAL_RESOLVER` | a registered server-side resolver, by code | V1 offers only what the data proves (D17). Proposed resolver: `NEAREST_UNIT_HOLDERS`, the eligible holders at the request unit, or else the nearest ancestor unit that has any. No inferred "my manager". |

Scope policies:
- `REQUEST_UNIT`: with several involved units, the candidates are the **intersection** of the eligible users of every involved unit, which includes tenant-wide holders (D16). An empty intersection → `NeedsAssignment (NoCandidateForAllUnits)`. A center-scoped user never approves a month that includes another center.
- `SPECIFIC_UNIT(id)`
- `TENANT`: holders tenant-wide only. Allowed only if the process allows it, and the candidate must hold `TASK_ACT` **tenant-wide** (`GetByPermissionAsync` without a unit, then filtered to tenant-wide holders; see doc 05).

Selection policies:
- `ASSIGNED_SINGLE`:
  - exactly one candidate → assigned
  - more than one → deterministic pick only if the level says `TieBreak = FirstConfiguredOrder` (SPECIFIC_USER order); otherwise `NeedsAssignment` (an admin picks)
  - none → `NeedsAssignment`
  The default is ASSIGNED_SINGLE with no automatic tie-break (D1, D2).
- `CANDIDATE_POOL_ANY_ONE`: every candidate in the persisted set sees the task and is notified, and the first eligible action completes the level. It is **never** "everyone with the role in the tenant": the pool is limited to the scope unit and to `TASK_ACT` holders, and it is capped (configurable per level, default 10; publishing fails above the cap).

Exclusions applied to every mode:
- separation of duties: the subject user, the actual submitter, and (D14) approvers of earlier levels of the same attempt
- inactive or locked users (holders only)
- users without `TASK_ACT` in scope
- These exclusions are applied **again at action time**, against the live directory and matrix. A candidate who fails is refused (403) and the task is re-evaluated. If no candidate is left, the task becomes `NeedsAssignment`.
- Nothing is skipped, and the pool is never widened automatically.

### 3.4 BusinessAdapter (port in `Approval.Contracts`)

```csharp
public interface IApprovalBusinessAdapter
{
    string ProcessType { get; }
    // Who the request is about and where it belongs; refuses invalid submissions (business rules).
    Task<ApprovalSubject> ValidateSubmissionAsync(ApprovalSubmitContext ctx, CancellationToken ct);
    // Safe, non-confidential summary + revision token; never money.
    Task<ApprovalSnapshot> BuildSafeSnapshotAsync(ApprovalSubject subject, CancellationToken ct);
    // May the current user see this business record's detail (beyond being a candidate)?
    Task<bool> AuthorizeViewAsync(ApprovalSubject subject, CancellationToken ct);
    // Re-check business state right before applying (revision, payments, reopen).
    Task<ApprovalApplyCheck> ValidateBeforeCompletionAsync(ApprovalSubject subject, string revision, CancellationToken ct);
    // Stage the business transition in the same unit of work. Must not call CompleteAsync.
    Task HandleApprovedAsync(ApprovalOutcome outcome, CancellationToken ct);
    Task HandleRejectedAsync(ApprovalOutcome outcome, CancellationToken ct);
    // V1: HandleChangesRequested == HandleRejected (no separate "changes requested" state; seam only).
    Task HandleChangesRequestedAsync(ApprovalOutcome outcome, CancellationToken ct);
    // Route + query from the frontend allow-list; no confidential data.
    ApprovalBusinessLink GetSafeBusinessLink(ApprovalSubject subject);
}
```

The other direction is a contract that Timesheet calls: `IApprovalRequests` in `Approval.Contracts`, with `IsEnabledAsync(processType, unit)`, `StartAsync(...)`, `GetActiveAsync(businessKey)` and `CancelActiveAsync(businessKey, reason)`. Every method only stages changes, so the caller's single `CompleteAsync` saves both sides.

## 4. Timesheet adapter summary (details in doc 03)

| Port method | Timesheet behavior |
|---|---|
| ValidateSubmission | `TimesheetLockRules.CanSubmit` unchanged. Subject = teacher user id. Involved units per D16: confirmed sessions' class units → Organization assignments → manual. Never taken from the client. Proxy only if the policy allows it, `LockAt` has passed (D6), and the caller holds `TIMESHEET.SUBMIT_ON_BEHALF` in **every** involved unit (D4). |
| BuildSafeSnapshot | Counts only: confirmed sessions, unconfirmed sessions, classes, hours. Revision = hash of (session ids, `UpdatedDate`, `CompletedAt`) of the month's owned sessions. No amounts and no KPI factors. |
| ValidateBeforeCompletion | Submission status is still `Submitted`, the revision is unchanged, no `PayrollPayment` exists (or, per D8, its state is acceptable), and the period still exists. |
| HandleApproved | Calls the **same domain operation as Finalize**: a behavior-preserving extraction `TimesheetMonthFinalizer` (an internal service with no endpoint), used only by the legacy handler and this adapter. It first re-validates the complete workflow (every level approved, pinned version, attempt, revision). It produces the same status, audit, `TIMESHEET_FINALIZED` and `PAYROLL_READY` (D9). `TASK_ACT` never grants `TIMESHEET.FINALIZE` (D10, doc 08 §2.2). |
| HandleRejected | Submission → `Reopened` (the existing meaning: the teacher can edit and must submit again). Teacher notice `APPROVAL_REJECTED` with the reason. |
| GetSafeBusinessLink | Route `/timesheets` plus the existing month-open mechanism (`year`/`month`), or the approval detail route (D11). |

## 5. Extensibility (documentation only; not implemented in V1)

A new process needs: an adapter class in the owning module, an `IApprovalProcess` registration (metadata), permissions in the owning module's catalog if it adds its own submit or on-behalf action, and tests. **No runtime engine edits.**

- **`PAYROLL.APPROVAL`, example only.**
  - Subject = (month, batch of teachers) or one teacher-month.
  - Unit = TENANT only, because payment permissions are not unit-scopable.
  - Snapshot = counts and **no amounts** in task titles; amounts stay behind `PAYROLL.PAYMENT_VIEW` in the Payroll screens.
  - HandleApproved stages the existing `ApprovePayroll` domain operation.
  - Its center managers must never be candidates (TENANT scope only).
- **`CLASS.OPEN`, example only.**
  - Subject = classroom draft.
  - Unit = the class's OrgUnit.
  - HandleApproved activates the class through Classroom's own logic.
  - This needs the Classroom module to reference Approval.Contracts (a graph change at that time).

No Payroll or Classroom source changes in V1.

## 6. What V1 deliberately does not do

- BPMN or a general workflow engine
- parallel or voting levels, conditional routing
- escalation timers or SLA jobs, delegation or out-of-office
- arbitrary expressions or SQL
- email for every task (D11)
- payroll or class adapters
- a background scheduler
