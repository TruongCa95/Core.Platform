# 06 — Integration, notifications, flags, rollback (proposal)

## 1. Timesheet integration: minimal changes (all Gate C, nothing now)

| Place | Change | Behavior when the mode is Off (default) |
|---|---|---|
| `SubmitTimesheetMonthCommandHandler` | After the existing checks, ask `IApprovalRequests.IsEnabledAsync(TIMESHEET.MONTH_APPROVAL, unit, year, month)`. **Enforce:** stage `StartAsync` (task L1 + its notices) and **skip** the legacy `TIMESHEET_SUBMITTED` broadcast (D11). **Shadow:** legacy path in full (including `TIMESHEET_SUBMITTED`), plus one `ApprovalShadowRuns` row (no instance, task, notice, audit line or business effect; doc 08 §2.5). If the binding is missing in Enforce, refuse the whole submit (409, config error). | **identical to today** (a test asserts this) |
| New `SubmitTimesheetMonthOnBehalfCommand` + endpoint `POST api/TimesheetClosing/submit-on-behalf` (`TIMESHEET.SUBMIT_ON_BEHALF`) | It reuses the same submission logic, with the subject = the given teacher and the actor = the caller. It is allowed only in Enforce mode, and only if the policy allows it. The legacy endpoint is unchanged. | endpoint refuses (409, "chưa bật luồng duyệt") |
| `FinalizeTimesheetMonthCommandHandler` | Its body is extracted into `TimesheetMonthFinalizer` (behavior-preserving; the existing tests must pass unchanged), which the adapter reuses. If an **active** instance exists → refuse (D7). | identical |
| `ReopenTimesheetMonthCommandHandler` | After the existing guard, stage `CancelActiveAsync`, or invalidate an Approved instance. | identical (no instance exists) |
| `MonthStatusDto` | **Additive** optional field `Approval` (status, current level label, "waiting for" count). No existing field changes. | null |
| `PayrollTimesheetSource.GetClosingStatusesAsync` (Timesheet) | **D8:** teacher-months held by an Enforce instance (InProgress / NeedsAssignment / ApplyFailed / Rejected) are not payroll-ready. B1: they are omitted from the result. B2: the result is unchanged and a new port method `GetApprovalHoldsAsync` is read by Payroll (Q1). | identical (no instance ⇒ nothing held) |
| Payroll (B2 only) | `ApprovePayrollCommandHandler` + `GetPayrollReportQueryHandler` skip held months; additive DTO field `ApprovalHeld` | identical |

"Unit" for the flag check is the set of **involved units**; the effective mode is the lowest across them (D16, D19).

## 2. Legacy compatibility and cutover

- **Legacy months:** months already Submitted or Finalized when the flag turns on stay on the legacy path. There are no retroactive instances, and an admin finalizes them as today (I6: no instance ⇒ legacy).
- **Cutover rule:** a month enters approval only when it is submitted **after** Enforce is on *and* the month is ≥ `EnabledFrom`. In-flight legacy submissions (Submitted, no instance) are finished on the legacy path. An optional admin action "đưa vào luồng duyệt" could start an instance for them later, but it is **not in V1**.
- **No mixing:** while an instance is active, the legacy Finalize for that record is refused (D7). Reopen stays available and cancels the instance.
- Existing endpoints, payloads and notification codes are untouched.

## 3. Notifications

- **New type codes**, as constants in `ApprovalMessages` (no inline literals):
  - `APPROVAL_TASK_ASSIGNED` → new candidates
  - `APPROVAL_REJECTED` → the subject, and the on-behalf submitter if different
  - `APPROVAL_NEEDS_ASSIGNMENT` → `TASK_MANAGE` holders (tenant-wide)
  - `APPROVAL_APPLY_FAILED` → `TASK_MANAGE` holders
  - `APPROVAL_SUBMITTED_ON_BEHALF` → the subject (D15)
- **Existing codes are kept.** On completion the shared finalizer emits the existing `TIMESHEET_FINALIZED` and `PAYROLL_READY`, exactly as the legacy Finalize does. There is no extra "approved" notice to the teacher, which avoids a duplicate.
- **Recipients:**
  - Only the persisted candidate set (`ApprovalTaskCandidates.IsCurrent`), minus the actor.
  - On reassignment, the old candidate rows close (their inbox and detail access ends) and only the new candidates are notified.
  - There is never a role broadcast.
- **Dedupe:** the `ApprovalNotificationDeliveries` unique `DedupeKey` (doc 04). A retry or replay sends nothing twice.
- **Email:** in-app only by default (`SendEmail:false`), like audit notices. D11 decides whether task assignment also emails.
- **Content:** the title and body use the subject's display name, month and level label, from `ApprovalMessages` constants. **There is no money.**
- **Deep link:**
  - Set `TargetRoute = "/approvals"` and `TargetQuery = "id={instanceId}"`. This needs `/approvals` added to `NOTIFICATION_TARGET_ROUTES` (`UI:src/features/notification/model/notificationTarget.ts`).
  - The detail opens as a Drawer on the `/approvals` page, so there is no `[id]` route and no prefix-guard problem.
  - Menu: a new group **"Phê duyệt"** (D23). `/approvals` has the permission-aware sections "Việc cần duyệt" (`TASK_ACT`), "Cấu hình quy trình" (`DEFINITION_VIEW`) and "Theo dõi phê duyệt" (`MONITOR_VIEW`). The menu item is visible with `APPROVAL.ACCESS` + any of the three.
  - Existing month deep links (`year`/`month` + `openMonth.ts`) are not changed.

## 4. Audit

Every approval action writes one `IAuditTrail` line (doc 04 §2), with `OrgUnitId` = the instance unit. The Timesheet business transition writes its **existing** `TimesheetAuditLog` line (`MonthSubmitted`/`MonthFinalized`/`MonthReopened`). The Finalize line's Reason says "qua luồng duyệt #{instance}" (an additive text; D9). Notices from the audit trail are not used, because the approval runtime sends its own deduped ones.

## 5. Transactions, failures, outbox

- One `CompleteAsync` per request covers the approval action + audit + notices + adapter transition (doc 02 §3.2).
- There is no outbox, consistent with the platform (guide rule 7: "not now, on purpose").
- Failures:

| Failure | Result |
|---|---|
| Business refusal at completion | `ApplyFailed` saved; retry by `TASK_MANAGE` |
| Infrastructure error | everything rolled back; the client retries with the same idempotency key |
| Directory or authz down | 503 (`UserDirectoryUnavailableException`); nothing saved; never "no candidates" |

## 6. Feature flag and staged rollout

- **Flag = data:** `ApprovalProcessSettings` per (tenant, process, `TENANT` | unit), Mode `Off` / `Shadow` / `Enforce`, with an Enforce period [From, To], default **Off**. There is no row ⇒ Off. The center-level row overrides the tenant row. It is changed only by **`APPROVAL.PROCESS_ENABLE`** (high-risk, separate from `DEFINITION_PUBLISH`) and audited. **Publishing never enables.** Enforce is refused unless a published binding exists for that scope.
- **Gate E sequence:**
  1. Publish definitions while the mode is Off. Run the simulation for real sample teachers per center and review it with the business.
  2. **Shadow** for one pilot center for one closing cycle. Legacy behavior is unchanged; resolution results are logged. Compare them with who actually finalized.
  3. **Enforce** for the pilot center from `EnabledFrom` = the next month. Monitor `NeedsAssignment`/`ApplyFailed` counts (monitor list).
  4. Widen center by center.

## 7. Rollback

1. Set the mode to Off (tenant or center). New submissions take the legacy path at once. History stays.
2. In-flight instances: either let them finish (approve and reject keep working while instances exist; only *new* instances stop), or an admin cancels them with a reason. A cancel sets the month to `Reopened`, so the teacher resubmits on the legacy path. **Recommended:** let them finish; cancel only if blocked.
3. The legacy Finalize becomes available again for any record without an active instance.
4. Do not revert the schema with live data. Code rollback is safe, because the tables are additive and unused when Off.
5. Permissions stay in the catalog; roles can simply stop holding them.

## 8. Auth service (D18 decided: option A)

Add an internal directory filter, `GET /internal/directory/tenants/{t}/users?roles=R1,R2&orgUnitId=U`:
- users holding any listed role **tenant-wide or in U or an ancestor**
- enabled, **unlocked** and not deleted, with the same tree rules as `holdersOf`
- implemented in `DirectoryService` with tests in `InternalDirectoryTest`/`OrgUnitScopeTest`

The existing `?roles=` behavior stays unchanged for its current callers. This is an Auth change, needs its own approval and has no Flyway migration.
