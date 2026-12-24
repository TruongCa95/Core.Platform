# 07 — Test matrix

## 1. Baseline (executed 2026-12-24, worktree with uncommitted Core changes; see doc 01 §7)

| Suite | Command | Result |
|---|---|---|
| Core build | `dotnet build Core.Platform.sln` | 0 errors, 6 warnings |
| Core tests | `dotnet test Tests/TimeSheetManagement.Tests` | 342: **338 pass, 0 fail, 4 skip** (MySQL: `SchemaReconciliationTests` ×3, `HighRiskRollbackTests` ×1) |
| Auth | `./mvnw test` (run offline, `-o`) | 196: **0 fail, 0 error, 12 skip** (`FlywayBaselineMySqlTest`) |
| UI | `npx tsc --noEmit -p .` / `npm run lint` / `npm test` | exit 0 / exit 0 (1 warning) / **105 pass** in 19 files |

**Unverified here:** the MySQL-backed tests (no `TEST_MYSQL_CONNECTION`/Docker in this run) and `npm run build`. They must run in a MySQL-capable environment before any Enforce rollout (Gate E blocker).

Every gate re-runs all of the above, and the counts must not drop: no existing test is removed or edited to pass, except for an additive assertion.

## 2. Regression: protected behavior (must stay green, unchanged)

| Area | Existing tests | Added in Gate C (mode Off ⇒ identical) |
|---|---|---|
| Timesheet submit/finalize/reopen/lock | `TimesheetClosingHandlerTests` (8), `TimesheetLockRulesTests`, `TimesheetOwnershipTests`, `SessionCompletionTests` | `WithApprovalOffSubmitNotifiesFinalizeHoldersAsBefore`; `WithApprovalOffFinalizeAndReopenAreUnchanged`; `TheExtractedFinalizerProducesTheSameStateAuditAndNotices` |
| Payroll / KPI | `Payroll/PayrollPaymentTests` (19), `KpiChangeRequestTests` (16), `TaxTests` | none. Payroll source is untouched (git diff check in review) |
| Audit / notices | `Audit/AuditTrailTests`, `AuditQueryTests` | – |
| Architecture / authz | `ModuleBoundaryTests`, `CatalogArchitectureTests`, `CatalogExportTests`, `PhaseTwoEnforcementTests` | graph allows Timesheet → Approval only; Approval owns its tables |
| UI | `notificationTarget.test.ts`, `openMonth.test.ts` | `/approvals` target accepted; month deep links unchanged |

## 3. New tests (Gate B core / C adapter / D UI)

Layer key:
- **U**: unit test on in-memory doubles (the pattern of `Payroll/PayrollTestDoubles.cs`)
- **EF**: real unit of work over EF in-memory (the pattern of `Organization/SaveAssignmentTests`), needed wherever tracking or unique keys matter
- **SQL**: MySQL (`Schema/MySqlTestDatabase`), needed for unique-with-NULL and concurrency tokens
- **API**: `PolicyApiFactory`

| # | Scenario | Layer | Gate |
|---|---|---|---|
| **Definition** | | | |
| T1 | Tenant default selected when no center override | U | B |
| T2 | Center override wins for its unit; another center gets the default | U | B |
| T3 | No published binding → submit refused (409), no instance, nothing auto-approved | U | B |
| T4 | Version pinning: publishing v2 mid-flight leaves the v1 instance on v1; the resubmission uses v2 | EF | B |
| T5 | Publish validation: empty levels, unknown role, inactive unit, unknown resolver, duplicate order, user without `TASK_ACT` in scope, pool above cap | U | B |
| T6 | A published version is immutable (edit → 409); edit = copy to draft | EF | B |
| **Submission** | | | |
| T7 | Self-submit (flag Enforce) → Submitted + L1 task; no `TIMESHEET_SUBMITTED` broadcast | U | C |
| T8 | On-behalf submit with `SUBMIT_ON_BEHALF` in the unit, reason and note → stored actor ≠ subject; audit says "thay mặt" | U | C |
| T9 | On-behalf refused: policy off / no permission / permission in another unit / missing reason / actor = subject | U+API | C |
| T10 | Subject without an employee record → `SubjectEmployeeId` null; never a fabricated id | U | C |
| T11 | Offboarded subject (user disabled) → refused like today (not a `SUBMIT` holder) | U | C |
| T12 | Duplicate submit / double click → one active instance (unique `ActiveKey`) | SQL | B |
| **Resolution / routing** | | | |
| T13 | L1 Manager → L2 Accountant → L3 Director in order; a level cannot be skipped | U | B |
| T14 | **Two centers with identically named Manager roles:** a Center A request creates 0 tasks and 0 notices for Center B | U | B |
| T15 | **Manager B calls approve/reject/detail by id directly** → 403/404, nothing saved | API | B |
| T16 | SPECIFIC_USER: only that user gets the task; a non-listed holder is refused | U | B |
| T17 | SCOPED_ROLE scoped to the request unit (an ancestor-held role counts, a sibling does not) — D18 | U | B |
| T18 | ORGANIZATIONAL_RESOLVER `NEAREST_UNIT_HOLDERS` walks up, and only up | U | B |
| T19 | CANDIDATE_POOL_ANY_ONE: the first approver completes the level; the others' tasks close; notices only to the pool | U | B |
| T20 | Ambiguous ASSIGNED_SINGLE pool → NeedsAssignment (`Ambiguous`) | U | B |
| T21 | SoD: an on-behalf accountant cannot approve L2 even if configured; the subject cannot approve; the same person cannot approve two levels (D14) | U | B |
| T22 | No eligible accountant → NeedsAssignment; nothing skipped; `TASK_MANAGE` notified | U | B |
| T23 | Director tenant-wide only: a unit-held `TASK_ACT` does not satisfy a TENANT level | U | B |
| T24 | Revoked/offboarded specific approver at action time → refused; the task goes to NeedsAssignment | U | B |
| T25 | Reassignment closes the old candidate's access (inbox, detail, action) and notifies only the new one | EF | B |
| T26 | ADMIN is not an implicit candidate | U | B |
| **Lifecycle** | | | |
| T27 | Reject requires a reason; records actor and level; month → Reopened; the teacher can edit | U | C |
| T28 | Resubmit → attempt 2 restarts at L1; attempt 1 history unchanged | EF | B/C |
| T29 | Revision mismatch (a `LOCKED_EDIT` change during approval) → approve refused `StaleRevision` | U | C |
| T30 | Final approve with a payment already created (K1) → ApplyFailed; no Timesheet change; retry after resolution | U | C |
| T31 | Admin reopen during approval → instance Cancelled; open tasks closed | U | C |
| T32 | Admin legacy finalize during approval → refused (D7) | U | C |
| T33 | Reopen after Approved (no payment) → Invalidated; the next submit creates a new instance | EF | C |
| **Concurrency / idempotency** | | | |
| T34 | Two concurrent approvals of one task → one succeeds, one gets 409; the level advances once | SQL | B |
| T35 | Retry with the same idempotency key returns the first result, with no second action | EF | B |
| T36 | Notification retry → no duplicate (`DedupeKey`) | EF | B |
| T37 | Directory unavailable → 503, nothing saved, never "0 candidates" | U | B |
| T38 | High-risk revocation before commit → 403, nothing saved (`HighRiskCommitCheck`) | SQL | B |
| **Security / confidentiality** | | | |
| T39 | Cross-tenant: an instance id from tenant T2 → 404 (tenant filter) | EF | B |
| T40 | No amounts in snapshot, task title, notice, audit summary (asserted on the strings) | U | C |
| T41 | Center-scoped viewer cannot open an instance of another unit | API | B |
| T42 | `DEFINITION_*` refused for a unit-only manager | API | B |
| **UI (Gate D)** | | | |
| T43 | Level editor model: add, remove, move up/down keep a contiguous order and stable StepKeys | vitest | D |
| T44 | Resolved-approvers preview renders count, names and errors from the simulate response | vitest (model) | D |
| T45 | Notification target `/approvals?id=` accepted; unsafe query dropped | vitest | D |
| T46 | Manual QA: keyboard-only flow, desktop + 375 px mobile, loading/empty/error states, approve button hidden for non-candidates (the server still enforces) | manual | D |

The UI has no component-test setup (V), so T46 stays manual unless adding a library is approved.

## 4. Tests added by the 2026-12-24 decisions

| # | Scenario | Layer | Gate |
|---|---|---|---|
| **D8: payroll readiness** | | | |
| T47 | An Enforce month in the chain (Submitted + InProgress) → `ApprovePayroll` skips it; the report has `CanApprove = false` | U | C |
| T48 | Legacy Submitted month (no instance) → still approvable (unchanged) | U | C |
| T49 | Shadow-mode month → still approvable (Shadow has no effect) | U | C |
| T50 | Approved instance → Finalized → approvable as today; KPI lock unchanged (`KpiChangeRules` counts Finalized only) | U | C |
| T51 | Rejected instance (Reopened) → not approvable; reopen guard never hit | U | C |
| T52 | `ApprovePayrollCommandHandler` is the only creator of `PayrollPayment` (architecture test: no other `PayrollPayments.AddAsync` caller) | U | C |
| T53 | Paid / approved payroll rows are never modified by any approval path (diff of rows before and after) | EF | C |
| **D10: finalize authority** | | | |
| T54 | A `TASK_ACT` holder without `TIMESHEET.FINALIZE` → `POST api/TimesheetClosing/finalize` 403 | API | C |
| T55 | `TimesheetMonthFinalizer` is referenced only by the legacy handler and the adapter (architecture test) | U | C |
| T56 | The adapter refuses an outcome whose levels are not all approved / wrong version / wrong attempt / stale revision | U | C |
| T57 | Finalize via approval = legacy Finalize output (status, `TIMESHEET_FINALIZED`, `PAYROLL_READY`, audit `MonthFinalized`) | U | C |
| **D16: involved units** | | | |
| T58 | One center → its override binding is used | U | C |
| T59 | Two centers → tenant default; L1 candidates = intersection; Manager A and Manager B are both refused; a tenant-wide or parent-unit holder qualifies | U | B/C |
| T60 | No confirmed sessions → Organization assignment unit; none or several → `NeedsAssignment (UnitUnresolved)`; manual set by `TASK_MANAGE` with a reason | U | C |
| T61 | A client-supplied unit id is ignored (no field in the command) | U | C |
| T62 | Mixed modes (A Enforce, B Off) → effective Off: the legacy path | U | C |
| **D18: Auth** | | | |
| T63 | `?roles=R&orgUnitId=U`: tenant-wide + U + ancestor holders; not sibling or descendant-only; locked/disabled/deleted excluded; inactive unit → none | Auth (`InternalDirectoryTest`, `OrgUnitScopeTest`) | B |
| T64 | `?roles=` without `orgUnitId` unchanged (an existing test still passes; a new regression test pins the old result) | Auth | B |
| **D19: flags** | | | |
| T65 | Publishing a definition leaves the mode Off | U | B |
| T66 | `PROCESS_ENABLE` needed to change the mode; `DEFINITION_PUBLISH` alone → 403 | API | B |
| T67 | Shadow writes only `ApprovalShadowRuns`: no instance, task, notification, audit line, Timesheet or Payroll difference vs Off | EF | C |
| T68 | Enforce outside [From, To] → legacy path | U | C |
| T69 | Enforce refused without a published binding for that scope | U | B |
| **D23: UI** | | | |
| T70 | Menu group "Phê duyệt" visibility rules (model test of `NAV_ITEMS` filtering) | vitest | D |
