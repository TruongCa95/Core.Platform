# 08 — Decision record

Status: all decisions and Q1–Q6 **answered by the user on 2026-12-24** (§3). The architecture direction is accepted; **Gate B awaits explicit approval** (doc 10). The conflicts K1–K11 are in doc 02 §1.

## 1. Final decision matrix

| # | Topic | Decision (final) | Where it is reflected |
|---|---|---|---|
| D1 | Default per level | `ASSIGNED_SINGLE`. A pool (`CANDIDATE_POOL_ANY_ONE`) only when the admin explicitly chooses it, capped (default 10), limited to the scope unit | 02 §3.3, 04 |
| D2 | Several members in scope | `NeedsAssignment` (an admin picks), or a deterministic pick by configured order when the admin lists users. No round-robin | 02 §3.3 |
| D3 | Reassign / re-resolve / retry | `APPROVAL.TASK_MANAGE`, tenant-wide only. Never to oneself; reason required; audited | 05 |
| D4 | Proxy permission | `TIMESHEET.SUBMIT_ON_BEHALF`, unit-scopable, not high-risk. Held by role `ACCOUNTANT` via the matrix (data) | 05, 06 |
| D5 | On-behalf reasons | `UNAVAILABLE`, `OTHER`; note required. `NO_ACCOUNT` is not offered for Timesheet (K4) | 04 |
| D6 | Cutoff / unavailability | Proxy submit is allowed only when `LockAt` has passed and the teacher has not submitted. The proxy states the reason and note; the chain reviews it. Availability is never inferred. Teacher self-submit rules are unchanged | 06 |
| D7 | Legacy Finalize during active approval | Refused (409). Reopen remains and cancels the instance | 03 |
| **D8** | Payroll readiness (K1) | **Option B with restrictions** (§2.1): only teacher-months under an approval instance created in **Enforce** mode are held back; historical/legacy behavior is unchanged; finalized or paid payroll is never touched; enforced in **every** backend payroll-approval path | 06 §1, 09 |
| D9 | Meaning of finalized | Last-level approval → the trusted adapter runs the **existing** Finalize operation (status, audit, `TIMESHEET_FINALIZED`, `PAYROLL_READY`). "Finalized" = attendance closed, **not** payroll | 02 §4, 03 |
| **D10** | Finalize authority | **Option A, strict separation** (§2.2): the final approver uses `TASK_ACT` on their own task only; **only the Timesheet adapter** invokes Finalize, after it re-validates the complete workflow; `TASK_ACT` never grants `TIMESHEET.FINALIZE` or the finalize endpoint | 02 §4, 05 |
| D11 | Notifications | Approval months: the exact candidates only; `TIMESHEET_SUBMITTED` broadcast replaced for those months; legacy months unchanged; approval notices in-app only; the existing finalize/payroll-ready emails are kept | 06 §3 |
| D12 | Missing approver / ApplyFailed | Notify `TASK_MANAGE` holders; manual reassign or retry; no timer, no bypass | 03 |
| D13 / D13b | Resubmit / withdraw | New attempt, restart at L1; no withdraw in V1 | 03 |
| D14 | Same person, several levels | Forbidden | 05 §3 |
| D15 | Notify subject on proxy | Yes; a rejection goes to both the subject and the proxy | 06 §3 |
| **D16** | Authoritative center (K3) | **Option A corrected** (§2.3): one center → that center's binding; several → tenant default and a reviewer authorized for **all** involved centers; none → Organization assignment, else manual resolution; never client-supplied; no parallel center approvals | 02, 03, 04, 05 |
| D17 | Org resolvers | `NEAREST_UNIT_HOLDERS` only | 02 §3.3 |
| **D18** | SCOPED_ROLE | **Option A:** an additive Auth directory filter for role holders in an org unit (§2.4); existing contracts unchanged | 06 §8, 09 |
| **D19** | Flags | **Off / Shadow / Enforce** (§2.5); default Off; Shadow has no business effect; Enforce only for explicit scopes and periods; publishing never enables; **separate publish and enable permissions** | 04, 05, 06 |
| D20 | Own-center approvals | Center-scoped approvers act only on requests whose every involved center is in their scope | 05 |
| D21 | Director tenant-wide | Only when the level is configured `TENANT`, and the holder has `TASK_ACT` tenant-wide | 05 |
| D22 | Edited / reopened months | As recommended: StaleRevision during approval; Reopen after approval → Invalidated; payroll-approved months cannot be reopened (unchanged) | 03 §4–5 |
| **D23** | UI | Menu group **"Phê duyệt"**; one route `/approvals` with permission-aware sections **Việc cần duyệt**, **Cấu hình quy trình**, **Theo dõi phê duyệt**; detail in a Drawer (`?id=`); antd 5, existing conventions, move up/down (no drag-and-drop package) | 06 §3, 09 |

Business facts (user, 2026-12-24):
- Roles today are `DIRECTOR` and `ACCOUNTANT`; there is no center-manager role yet.
- A teacher can teach in more than one center in the same month.

## 2. Precise rules of the restricted decisions

### 2.1 D8: payroll readiness

- **Authoritative source (V):**
  - `IPayrollTimesheetSource.GetClosingStatusesAsync` is the **only** input of payroll readiness (`PayrollPayments.IsReadyForApproval`).
  - `ApprovePayrollCommandHandler` is the **only** code that creates a `PayrollPayment` (`_unitOfWork.PayrollPayments.AddAsync`, line 83). There is no import, bulk or automatic path.
  - The other readers of `GetClosingStatusesAsync`:
    - `GetPayrollReportQueryHandler` (status label + `CanApprove`)
    - `KpiChangeRules.GetMonthInfoAsync` (counts **only `Finalized`**, so it is not affected by holding back Submitted months)
- **Rule:** a teacher-month is *held* when it has an **active** approval instance (`InProgress`/`NeedsAssignment`/`ApplyFailed`) created under Enforce. A held month is not payroll-ready.
  - Rejected months are Reopened, which is already not ready.
  - Not held: legacy months (no instance), Shadow-mode months (Shadow creates no instance), and Approved instances (the month is then Finalized and ready as today).
  - Records already Finalized, Approved-for-pay or Paid are never changed.
- **Implementation: B2 (user, Q1, 2026-12-24)**, a minimal additive Payroll change, an approved exception to spec §2.4. It lands in Gate C:
  - `IPayrollTimesheetSource` gains `GetApprovalHoldsAsync(year, month)` → a set of held teacher ids. It is a default interface method returning an empty set, so every existing implementer and test double behaves as today.
  - Timesheet's `PayrollTimesheetSource` implements it from the Approval contract (active Enforce instances).
  - `GetClosingStatusesAsync` is **unchanged**.
  - `ApprovePayrollCommandHandler`: a held teacher is skipped with a new reason `ApprovalInProgress` (text in `PayrollMessages`). This is the backend readiness enforcement, and the only payroll-approval path.
  - `GetPayrollReportQueryHandler`: `CanApprove = false` for held rows and an additive DTO field `ApprovalHeld`. The closing status label stays the true one ("Đã submit").
  - UI `PayrollReportPage.tsx`: the tag **"Đang trong luồng duyệt"** when `approvalHeld`.
  - No change to calculations (`IMonthlyPayrollCalculator`, tax, adjustments), to payment rows, or to Revoke/MarkPaid/UndoPaid.
- **Regression tests, every report state** (Gate C):
  - none, Submitted (legacy), Finalized (legacy), Reopened
  - Submitted + active instance (held), Rejected (Reopened), Approved instance (Finalized)
  - payment Approved, payment Paid
  - Shadow-mode month
  - and, for each state: `CanApprove`, the status label, `ApprovalHeld`, the amounts identical to today
  - plus ApprovePayroll skip reasons, unchanged KPI locks, and unchanged Revoke/MarkPaid/UndoPaid.

### 2.2 D10: finalize authority

- `TimesheetMonthFinalizer` (extracted from `FinalizeTimesheetMonthCommandHandler`, behavior-preserving) is an **internal** Timesheet service: no endpoint and no MediatR request. It is reachable only from:
  - (a) the legacy handler, after its existing `EnsureAsync(Finalize)` + high-risk check;
  - (b) `TimesheetMonthApprovalAdapter.HandleApprovedAsync`.
- The adapter calls it only when the runtime passes an `ApprovalOutcome` built from a persisted instance whose **every level has an Approve action and whose status is being set to Approved in the same unit of work**. The adapter re-checks this (pinned version, attempt, revision) and refuses otherwise.
- `TASK_ACT` is not added to any Timesheet endpoint. The legacy `POST finalize` keeps `TIMESHEET.FINALIZE` + `IsHighRisk`. An architecture test asserts that the finalizer is referenced only by those two classes.
- Existing Finalize validation, audit line (`MonthFinalized`, Reason "qua luồng duyệt"), `TIMESHEET_FINALIZED` and `PAYROLL_READY` are preserved, with an identical-output test.
- The approve endpoint itself is high-risk (`APPROVAL.TASK_ACT`, `IsHighRisk`), so `HighRiskCommitCheck` re-checks the approver right before the save.

### 2.3 D16: authoritative center(s)

At submit, the adapter computes the **involved units** server-side:
1. The units of the classes (`ClassRooms.OrgUnitId`) of the teacher's **confirmed** sessions (`CompletedAt != null`) of that month.
2. If there are none, the teacher's Organization assignments effective in that month (`IEmployeeAssignmentSource.FindByUserAsync` → `GetAssignmentsAsync`).
3. If there are still none, or the assignments give several units with no sessions: **manual resolution**. The instance starts on the tenant default; L1 becomes `NeedsAssignment (UnitUnresolved)`. A `TASK_MANAGE` holder sets the unit(s) with a reason (an active `CanOwnData` unit). This is audited, and re-resolution follows.

Binding:
- exactly one involved unit → that unit's override if published, else the tenant default;
- several units → **tenant default**.

The mode (D19) is the **lowest** mode across the involved units (Off < Shadow < Enforce), so a multi-center month enters Enforce only if every involved center is Enforce.

`REQUEST_UNIT` levels with several units resolve to **the intersection**: users eligible (role/permission) in **every** involved unit, which includes tenant-wide holders. If the intersection is empty → `NeedsAssignment (NoCandidateForAllUnits)`. A reassign must pass the same all-units check.

There are no parallel or per-center tasks in V1. A center-scoped manager can never approve a month that includes another center's sessions.

### 2.4 D18: Auth extension

- Add, additively, `GET /internal/directory/tenants/{t}/users?roles=R1,R2&orgUnitId=U`. It returns users holding any of the roles tenant-wide, or in U or an ancestor of U (the same tree rules as `holdersOf`: an active assigned unit, ADMIN never in a unit), who are enabled, **unlocked** and not deleted.
- Without `orgUnitId`, `?roles=` behaves **exactly** as today (tenant-wide `UserRoles`, current filters); existing callers are untouched.
- Scope `directory.read`, validation as today, and new tests.
- Core: a default interface method `IUserDirectory.GetByRolesInUnitAsync` (existing doubles compile unchanged) implemented in `AuthServiceUserDirectory`.
- The resolver always intersects role holders with `TASK_ACT` holders in the same scope. A role alone never makes an approver.

### 2.5 D19: flags

- Table `ApprovalProcessSettings` per (tenant, process, `TENANT` | unit): Mode, `EnabledFromMonth` (required for Enforce), `EnabledToMonth` (optional). No row = Off. A unit row overrides the tenant row.
- Mode changes need **`APPROVAL.PROCESS_ENABLE`** (high-risk, tenant-wide). Publishing needs `APPROVAL.DEFINITION_PUBLISH` (high-risk, tenant-wide). **Publishing never changes the mode.**
- **Shadow:** the legacy submit runs exactly as today. In addition, the resolver runs read-only and one row is written to `ApprovalShadowRuns` (approval-owned: resolved candidates and blocked reasons; no instance, task, notification, audit notice or Timesheet/Payroll effect). The rows are visible in "Theo dõi phê duyệt".
- **Enforce:** only for months in [From, To] and units in Enforce.
- Turning the mode back to Off never deletes history and never changes existing records.

## 3. Answers to Q1–Q6 (user, 2026-12-24)

| # | Answer | Binding rules |
|---|---|---|
| Q1 | **B2** | §2.1: Enforce months only; legacy Payroll behavior unchanged; no calculation change; no change to finalized or paid records; backend readiness enforced; regression tests for every report state |
| Q2 | **Deferred to rollout** | The engine supports SPECIFIC_USER, SCOPED_ROLE and registered organizational resolvers. No approver is hard-coded |
| Q3 | **Approved with restrictions** | A multi-center or unresolved instance's audit lines have no unit, so only tenant-wide `AUDIT.VIEW` holders see them; the summaries hold no center-specific or confidential data |
| Q4 | **Approved with restrictions** | Only tenant-wide `TASK_MANAGE` resolves ambiguous centers and assigns. `TASK_MANAGE` does not bypass business authorization: the chosen approver must pass the full eligibility check (`TASK_ACT` and role in **every** involved unit, active, separation of duties). A reason is required and an audit line written each time. An ineligible user is refused (403). The candidate pool never grows silently: only the named user is added |
| Q5 | **Approved conditionally** | Existing Auth contracts preserved (additive parameter only); no cycles (Approval references no module; Timesheet → Approval.Contracts; Payroll → nothing new); existing RBAC reused; **no automatic grants** (see doc 10 §2.4 on the `ADMIN` system role); disabled by default |
| Q6 | **Deferred to rollout** | — |

## 3b. Earlier blocking questions (closed)

| # | Question | Options | Recommendation |
|---|---|---|---|
| **Q1** | D8 implementation | B1 (Payroll untouched; held months show "Chưa submit" in the payroll report) / B2 (accurate "Đang trong luồng duyệt" label; small additive Payroll change, an exception to spec §2.4) | **B2** if you accept the exception (honest UI); otherwise B1 |
| **Q2** | Level 1 approver source today | (a) create a tenant role (e.g. "Quản lý trung tâm") held per center and use SCOPED_ROLE; (b) SPECIFIC_USER per center override until such a role exists | (a) as data, when you are ready; (b) works meanwhile |
| **Q3** | Audit visibility of a multi-center instance (`AuditRecord` has one `OrgUnitId`) | (a) no unit → visible to tenant-wide auditors only; (b) one line per involved unit | **(a)** (no cross-center exposure) |
| **Q4** | Who may set the unit in manual resolution (§2.3 step 3) | `TASK_MANAGE` (tenant-wide) | as stated |
| Q5 | Pilot scope / month (Gate E) | | not blocking now |
