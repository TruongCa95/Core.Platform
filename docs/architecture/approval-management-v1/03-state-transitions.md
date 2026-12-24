# 03 — State transitions (proposal)

Status: **decisions applied (2026-12-24), awaiting final approval.** The Timesheet states are VERIFIED (doc 01 §1). The approval states are proposed.

## 1. Existing Timesheet month states (V, unchanged)

`TimesheetSubmissions.Status` for one (teacher, year, month); "none" means no row.

| From → To | Trigger (handler) | Guard today |
|---|---|---|
| none / Reopened → **Submitted** | `SubmitTimesheetMonthCommandHandler` (self only) | `LockAt` set (`CanSubmit`) |
| any (incl. none) → **Finalized** | `FinalizeTimesheetMonthCommandHandler` (`FINALIZE`, HR) | none on state |
| any (incl. none) → **Reopened** | `ReopenTimesheetMonthCommandHandler` (`REOPEN`, HR) | no `PayrollPayment` |

Pay is approvable when the month is Submitted or Finalized (`PayrollPayments.IsReadyForApproval`). See K1.

## 2. Approval states (proposed)

**Instance.Status**:
- `InProgress`
- `NeedsAssignment`, a sub-state of InProgress: the current task has no eligible approver
- `ApplyFailed`
- `Approved` (terminal-success; the business transition saved)
- `Rejected` (attempt ended; waiting for resubmit)
- `Cancelled` (terminal; for example the month was reopened)
- `Invalidated` (terminal; a completed approval undone by a later business change)

**Task.Status**:
- `Pending`
- `NeedsAssignment`
- `Approved`
- `Rejected`
- `Cancelled` (attempt cancelled)
- `Superseded` (reassigned; old candidates lose access)

**Attempts:** after the doc 04 review, an attempt **is** an instance row (`AttemptNo`, `PreviousInstanceId`). Every resubmission (#8, #12 below) creates a new row. `Rejected`, `Cancelled`, `Approved` and `Invalidated` are terminal for their row, and free the `ActiveKey`.

### 2.1 Instance transition matrix

| # | From | Event | Guard (server, at action time) | To | Timesheet effect (adapter, same transaction) | Notices (exact recipients) |
|---|---|---|---|---|---|---|
| 1 | (no active instance) | **Submit** (self or on behalf) | flag on for (tenant, unit) (D19); binding found; `ValidateSubmission`; no active instance (unique `ActiveKey`) | InProgress, attempt 1, task L1 | Submission → `Submitted`, the legacy write unchanged | L1 candidates only (`APPROVAL_TASK_ASSIGNED`). If on behalf, also the subject (D15) |
| 2 | InProgress | **Approve** level k < n | actor ∈ active candidates; live eligibility; SoD; `TaskVersion` matches | InProgress, task k+1 created | none | L(k+1) candidates |
| 3 | InProgress | **Approve** level n (last) | as #2 plus `ValidateBeforeCompletion` ok | **Approved** | Finalize via the shared finalizer: `Finalized`, `TIMESHEET_FINALIZED`, `PAYROLL_READY`, audit `MonthFinalized` (D9) | the existing notices only. No extra "completed" notice to the teacher (avoids duplicates) |
| 4 | InProgress | **Approve** level n, apply check fails | `ValidateBeforeCompletion` returns a reason (revision changed, payment exists, status not Submitted) | **ApplyFailed** (the approval action is saved) | none | the subject's handling admins (D12) |
| 5 | ApplyFailed | **ApplyRetry** | `APPROVAL.TASK_MANAGE`; check passes now | Approved | as #3 | as #3 |
| 6 | ApplyFailed | **Reject back** | `TASK_MANAGE`, reason required | Rejected | as #7 | as #7 |
| 7 | InProgress | **Reject** (any level) | actor eligible; reason required (`Reason` 1..500) | **Rejected** | Submission → `Reopened`, so the teacher edits and resubmits. This reuses the existing meaning of Reopened; there is no new Timesheet status | subject (and the on-behalf submitter): `APPROVAL_REJECTED` |
| 8 | Rejected | **Resubmit** | as #1 (the binding is re-selected, so a newer published version may apply) | a **new instance row**, AttemptNo n+1, InProgress, **restart at L1** (D13) | → `Submitted` | L1 candidates |
| 9 | InProgress / NeedsAssignment / ApplyFailed | legacy **Reopen** by an admin | existing guard (no payment) | **Cancelled** (attempt Cancelled, open tasks Cancelled, candidates lose access) | existing Reopen, unchanged | existing `TIMESHEET_REOPENED`; open-task candidates get their tasks closed (no notice, D11) |
| 10 | InProgress / NeedsAssignment / ApplyFailed | legacy **Finalize** by an admin | **D7 (decided): refused** (409, "đang trong luồng duyệt") | (unchanged) | none | – |
| 11 | Approved | legacy **Reopen** | existing guard (no payment) | **Invalidated** | existing Reopen | existing |
| 12 | Invalidated / Cancelled | **Submit** again | as #1 | a **new** instance (the old one stays as history) | → `Submitted` | L1 |
| 13 | InProgress | task becomes un-resolvable (offboarded, role revoked, no candidates, no candidate for all involved units, unit unresolved — D16) | detected at action time or on re-resolve | NeedsAssignment | none | `TASK_MANAGE` holders in scope (D12) |
| 14 | NeedsAssignment | **Reassign** / **Assign** | `TASK_MANAGE`; the new assignee passes eligibility and SoD | InProgress | none | **only** the new assignee(s); the old candidates' access is revoked |
| 15 | any active | **Withdraw** by the subject | D13b (not recommended for V1) | – | – | – |

Invariants:
- **I1.** At most one active instance per (tenant, processType, businessKey), enforced by the unique `ActiveKey`.
- **I2.** At most one non-terminal task per attempt.
- **I3.** A level advances only through an `Approve` action row whose `(TaskId, Kind)` is unique. A concurrent second approve fails with 409, either on the task `Version` or on the unique index.
- **I4.** No transition skips a level; there is no "approve all".
- **I5.** Approval never writes Timesheet tables. Only the adapter does, using Timesheet's own repositories, in the same unit of work.
- **I6.** A Timesheet month with **no instance** follows the legacy path exactly. A month **with an active instance** follows the approval path; the legacy Finalize is refused there (D7). There is never a mixed path on one record.

## 3. Combined view (Timesheet × Approval)

| Timesheet status | Instance | Meaning | Teacher can edit? (`CanEdit`, unchanged) | Pay approvable? |
|---|---|---|---|---|
| none / Reopened | none | not handed in (legacy) | yes, if unlocked or Reopened | no |
| Submitted | none | legacy submitted (e.g. before enablement) | no | **yes** (today) |
| Submitted | InProgress / NeedsAssignment / ApplyFailed | in the approval chain | no | **K1: yes today.** D8 decides whether it stays so |
| Finalized | Approved | approved and finalized | no | yes |
| Finalized | none | legacy finalized | no | yes |
| Reopened | Rejected | rejected, being corrected | yes | no |
| Reopened | Cancelled / Invalidated | admin reopened | yes | no |

## 4. Revision mismatch (month changed during approval)

- At submit, the adapter stores `SnapshotRevision`. A teacher cannot edit a Submitted month, but `TIMESHEET.LOCKED_EDIT` holders can (`TimesheetLockGuard`).
- At each approve, the detail shows "the data changed since submission" if `BuildSafeSnapshot().Revision` differs. Approving is **refused** in that case (409, reason `StaleRevision`). The approver must reject, so the teacher resubmits and the chain restarts.
- At the final approve, the same check runs in `ValidateBeforeCompletion`. If the race happened between the check and the save (it cannot within one transaction, but a write by another request can land after the save), the result is #4 `ApplyFailed`.
- It is never approved silently.

## 5. Reopen after approval, and payroll impact

- Reopen is already refused once pay is approved or paid (`ReopenTimesheetMonthCommandHandler`), and this does not change.
- If pay is not yet approved, Reopen invalidates the approval (#11). The teacher must resubmit, and a new instance runs the chain again.
- "Finalized attendance" ≠ "finalized payroll". The approval outcome is attendance-only. Payroll keeps its own approve and pay steps, unchanged.
- **Payroll impact (D8, decided; Q1 = B2):** a teacher-month with an active Enforce-mode instance (InProgress / NeedsAssignment / ApplyFailed) is **not payroll-ready**. Rejected months are Reopened, which is already not ready. The payroll report shows the real closing status plus the tag "Đang trong luồng duyệt". No `PayrollPayment` can therefore be created during the chain, and a rejection (→ Reopened) can never hit the reopen guard for those months.
- Legacy months (no instance) keep today's rule: Submitted is approvable.
- Defensive case: if a payment exists anyway (data created before enablement), the adapter refuses the reject or apply with a clear message ("lương đã được duyệt — thu hồi duyệt lương trước") → `ApplyFailed`, and nothing changes silently.

## 6. Combined view after D8 (Enforce months)

| Timesheet | Instance | Pay approvable? |
|---|---|---|
| Submitted | InProgress / NeedsAssignment / ApplyFailed | **no (held)** |
| Reopened | Rejected | no (as today for Reopened) |
| Finalized | Approved | yes (as today) |
| Submitted | none (legacy or Shadow) | yes (unchanged) |
