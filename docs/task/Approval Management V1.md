# APPROVAL MANAGEMENT V1 — CLAUDE CODE EXECUTION SPECIFICATION

> Run from the repository root. This document is a gated implementation instruction, not authorization to implement everything. The project is already functional. Preservation of existing behavior is the top priority.

## 0. Mission and non-negotiable rules

Act as a principal engineer and security-minded domain architect. Build a **small, reusable, configurable sequential approval module** for an existing multi-tenant, multi-center application. First integration is Timesheet monthly closing; Payroll and Class.Open are **future adapter examples only**, not implementation scope. Frontend uses Ant Design 5. Discover backend stack, actual entity/handler names, database, permission model, test infrastructure and conventions from code; do not assume them.

**STOP GATES**
- Gate A: READ-ONLY discovery, risk assessment and design documents only. STOP for explicit user approval before source changes or migrations.
- Gate B: After approval, implement ONLY the specifically approved phase, run tests and STOP for acceptance. Repeat for each phase.
- Never infer that approval of the architecture means approval to implement all phases.
- Do not install dependencies, add migrations, refactor unrelated modules or change production data without separate explicit approval.
- If a requirement conflicts with current business rules, document the conflict and STOP. Never silently reinterpret existing semantics.

**V1 in scope**: sequential dynamically configured approval levels with specific-user, scoped-role and organizational approver assignment; tenant default and optional center override; versioned published definitions; submit and authorized submit-on-behalf; no-self-approval; reject, resubmit; audit, notifications, inbox, minimal AntD 5 editor with reorder; strict tenant/center authorization; safe adapter integration and rollback.

**V1 out of scope**: BPMN, Camunda/Flowable, arbitrary graph/state machine, Jira-like tasks, parallel voting, general automation, scripting, complex conditional routing, advanced delegation/escalation, new Payroll/Class business flows. Keep extension seams, not speculative features.

## 1. Existing behavior preservation: evidence required

Inspect exact source paths, types, methods, API contracts, database schema and tests for:
1. Timesheet teacher/employee month submission; finalization; reopening; month closing cutoff set/clear; permission checks; center/tenant scoping; month/year deep-link behavior.
2. Payroll approve/revoke/paid/undo-paid and KPI approval paths, to ensure **no accidental changes**; tenant-wide confidential salary amounts versus center/unit audit visibility.
3. Existing audit trail, including before/after status and actor identity; existing notification type codes and duplicate-notification prevention; localization/message classes.
4. Existing role assignments, center-manager/leader/accountant/director permissions and actual role IDs; employees without accounts and inactive/offboarded users; any existing proxy/substitute actions.
5. Current data locking, finalized timesheet invariants, payroll eligibility, idempotency, transactions, optimistic concurrency, migration and test patterns.
6. Existing AntD 5 layouts/components/theme, form and access guards.

**Context clues, NOT verified repository facts:** Prior development notes mentioned Timesheet month submit/finalize/reopen/cutoff audit, Payroll approve/pay/KPI audit, notification deep links using year/month, and tenant-only payroll amount visibility. Verify in code. Do not blindly reproduce these as facts or rename notification contracts.

Produce a baseline inventory: existing endpoint/command -> current permissions -> state before/after -> audit/notification side effects -> tests -> proposed impact. Explicitly list **unchanged behaviors** and identify conflicts with the new approval line. Capture baseline test commands/results; never claim tests ran unless executed.

## 2. V1 product behavior

### 2.1 Workflow configuration
- Registered `processType` string (initial `TIMESHEET.MONTH_APPROVAL`; future `PAYROLL.APPROVAL`, `CLASS.OPEN` are not wired in V1).
- Tenant default published definition, optional center override where process scope allows. Selection precedence: valid center-specific published definition, else valid tenant default, else **block with configuration error**, never auto-approve.
- Definition states Draft / Published / Retired. Published versions immutable; instances pin version and relevant submission snapshot. New publication only affects new instances.
- Ordered approval steps with stable step IDs, label, assignment mode (`SPECIFIC_USER`, `SCOPED_ROLE`, `ORGANIZATIONAL_RESOLVER`), explicit tenant/center scope, recipient policy, and required status. No parallel steps in V1.
- If multiple roles are listed on a step, an explicit candidate policy determines who receives a task; `ANY_ONE` means one eligible person completes the step, not one vote per role. Never broadcast by role alone. Clearly document semantics.
- Publish-time validation: nonempty steps, no invalid roles, no missing tenant/center scope, at least one resolvable approver in simulated examples, no ambiguous binding, no forbidden self-approval configuration, no orphaned steps.

### 2.2 Submission policy (separate from approval steps)
- Primary submitter: subject Teacher/Employee with a valid account and existing permission, subject to current Timesheet rules.
- Authorized submit-on-behalf: scoped Accountant Manager/Leader **only** if explicitly permitted by tenant policy and applicable reason (e.g. no account, unavailable at configured cutoff). These are examples, not automatic legal/business rules.
- Determine 'no account', 'unavailable/off', and cutoff using **verified existing data**; if absence cannot be reliably determined, require authorized manual reason/verification instead of inventing attendance status.
- Store `subjectEmployeeId`, `actualSubmittedByUserId`, `submittedOnBehalf`, reason code/free-text, time, tenant/center, month/year and relevant evidence. Never impersonate the employee; UI and audit must say 'submitted on behalf of'.
- Submit-on-behalf is not automatic merely because a deadline passes. Preserve existing cutoff enforcement; if proxy submission after cutoff conflicts with current rules, present an explicit business decision and do not bypass the cutoff.
- If employee has no account, subject identity remains employee ID; do not fabricate user ID.

### 2.3 Approval line example (configuration, not hardcoded runtime)
- Submission: Teacher/Employee OR authorized Accountant Manager/Leader on behalf.
- Level 1: Manager, correct center scope.
- Level 2: Accountant Manager OR Accountant Leader, appropriate configured scope.
- Level 3: Director, tenant scope.
- Completion: emit a durable approval outcome; Timesheet adapter rechecks current business state and invokes **existing** domain operations as authorized. Approval is not automatically equivalent to finalization unless explicitly mapped and approved after discovery.
- Approver resolver must check actual user identity, active status, role membership, tenant/center scope, current permission and no-self-approval rule at action time. A submitter with an accountant role cannot approve their own Level 2 task. Find another eligible user or mark blocked for admin resolution. Never silently skip or auto-approve a step.
- No eligible approver -> explicit `NeedsAssignment/Blocked` state and authorized admin resolution; no bypass.
- Reject requires reason, records actor and step, and returns to a defined correction/resubmission path. Resubmission creates a new attempt or revision with immutable prior audit history and clear policy for restarting from Level 1 (recommended default); decide during design gate.
- Two simultaneous approvals and retries must not advance twice. Prevent duplicate active requests for the same tenant/process/business record/month/attempt.

### 2.4 Business state and existing behavior
- Approval runtime NEVER updates Timesheet/Payroll/Class tables directly. Timesheet adapter owns domain validation and state transitions.
- Existing finalization, reopening and cutoff handlers remain authoritative until an explicitly approved migration. Do not replace existing endpoint behavior in place or break callers.
- Define how legacy already-submitted/finalized months behave (default: leave unchanged; only new opt-in requests use approval line).
- Define what happens if month changes while approval is in progress: detect revision mismatch; block completion and require a deliberate resubmit/review. Never approve stale data silently.
- If Timesheet is reopened after approval or already used for payroll, define invalidation and impact handling; never silently treat finalized attendance as finalized payroll.
- Maintain existing notification type codes and deep links; avoid duplicate notifications; use existing audit and localization conventions.
- Payroll and Class integration are **architecture demonstration only** for V1; no changes to their source code.


## 2.5 MANDATORY: Dynamic and precisely targeted approver assignment

The workflow MUST be genuinely configurable per tenant/center/process/version. Admins can add, remove, reorder and configure levels, choose approvers and publish new versions **without source-code edits**. The Timesheet Manager -> Accountant -> Director example is a default configuration only, never a hardcoded engine path.

Each approval level supports these **assignment modes**:
1. `SPECIFIC_USER`: admin selects one or more explicit user IDs from a permission-filtered picker; define whether one designated assignee or an explicitly chosen candidate pool is intended. No broad role-based broadcast.
2. `SCOPED_ROLE`: resolve role membership **within an explicit, validated scope** such as the request's center, a specified center, or tenant only when the process and permissions explicitly allow it. Role alone is insufficient.
3. `ORGANIZATIONAL_RESOLVER`: resolve a known relationship such as the employee's assigned manager or center manager through a registered server-side resolver; no arbitrary expressions or inferred manager relationships.

**Default policy:** exactly one designated eligible approver per level where feasible. If multiple candidates are configured, require an explicit strategy (`ASSIGNED_SINGLE` with deterministic assignment or authorized manual assignment; or `CANDIDATE_POOL_ANY_ONE` with visible task and notifications restricted to that exact scoped pool). Candidate pools must never silently become all users with a role across the tenant. Define tie-breakers and reassignment rules before implementation.

**Scope resolution:** request subject's tenant/center and business reference are authoritative; do not trust client-supplied center IDs. A center-specific workflow binds to the correct center. Tenant-level approvers must have explicit tenant-wide authorization. Validate configured specific users belong to the permitted tenant and satisfy process/step access; revalidate active status, role/scope eligibility, separation of duties and data access at action time. If configured user leaves or loses access, block/reassign through an authorized process, never auto-expand the recipient pool.

**Notification contract:** approval task creation yields an exact recipient set from persisted resolved assignments. Only these recipients may receive approval-request notifications. No notification to other center managers merely sharing a role. Notifications must be idempotent and linked to the exact task/business month using existing notification contracts; preserve existing Timesheet notifications and prevent duplicate or misleading notices. On reassignment, revoke/close old task visibility and notify only the newly assigned recipient(s). Do not leak subject or payroll confidential data in titles/previews.

**Required worked example:** Teacher in Center A submits month. Level 1 configured `SCOPED_ROLE: MANAGER / REQUEST_CENTER`, optionally narrowed to a specific Manager A. Only Manager A (or explicitly configured Center A candidate pool) gets task and notice. Manager B at Center B receives neither and cannot approve by direct API. Level 2 can specify Accountant C, not the accountant who submitted on behalf. Level 3 can specify a Director with tenant scope. Show both the exact resolved user IDs and rejection/blocked outcomes in simulation, without exposing unauthorized user data.

**Admin UI:** assignment-mode radio/select, user picker filtered by tenant/center and eligible permissions, scope selector, role selector, assignment policy selector, a 'Resolved approvers preview' with exact recipient count and names, and a publish-time warning/error for ambiguous/missing recipients. Server validates every selection; client filters are UX only.

**Data model:** persist assignment mode, explicit configured user IDs or scoped role/resolver identifier, scope policy, selection policy, and resolution snapshot per task/step; include assignee and candidate identifiers, assignment/reassignment history, and notification dedupe key. Do not resolve against all tenant users without an explicit tenant-wide step.

**Mandatory tests:** two centers with identically named Manager roles; Center A request must generate zero tasks and zero notifications for Center B; direct API approval by Manager B forbidden; explicit user selection; revoked/offboarded specific approver; ambiguous candidate pool; on-behalf accountant SoD; tenant-wide Director only if explicitly authorized; reassignment revokes old access; notification retry does not duplicate delivery.

## 3. Minimal architecture

Use four clear boundaries aligned with existing code conventions:
1. **ApprovalDefinition**: process registry/adapter registration, tenant/center binding, ordered versioned levels, submission policy.
2. **ApprovalRuntime**: instance/attempt, current step, task, actions, reject/resubmit, concurrency/idempotency.
3. **ApproverResolver**: specific user, scoped role and organizational assignment, eligibility, no-self-approval, missing approver state, and exact notification recipient selection.
4. **BusinessAdapter**: ValidateSubmission, BuildSafeSnapshot, AuthorizeView, ValidateBeforeCompletion, HandleApproved/Rejected/ChangesRequested, GetSafeBusinessLink.

Keep adapter interface narrow and stable. New process type should require adapter + registry metadata + permissions + tests, **not edits to runtime engine**. No arbitrary SQL/JS from admin configuration.

Model (adapt to existing DB conventions, not mandatory names):
- approval_process_types / approval_definitions / approval_definition_versions / approval_levels / approval_bindings
- approval_instances / approval_attempts / approval_tasks / approval_actions
- reuse audit/outbox/notification tables when appropriate; add tables only if necessary.

Document keys, tenant/center filtering, indexes, unique active-instance constraint, idempotency key, optimistic concurrency token, snapshot/revision, actor, subject, version, and append-only action history. Keep sensitive business payload out of generic task/audit summaries.

**Failure boundary:** workflow approval and business transition may not be atomic if separate services/transactions. Use existing transaction/outbox patterns, idempotent callbacks, `ApprovedPendingApply`/`ApplyFailed` and explicit retry/reconciliation. Do not report Timesheet finalized until actual business operation succeeds.

## 4. Security invariants

- Every read/write enforces tenant and center scope on the server; UI hiding is not authorization.
- Workflow management permissions separate from submit/approve/audit permissions; Tenant Admin or explicitly delegated admins may publish; Center Manager cannot edit workflows merely by role.
- Never let center-scoped users see confidential payroll totals or cross-center amounts, including task titles, metadata, notifications, exports or audit.
- No self-approval by **user identity**, even if multiple roles. No role-based bypass through proxy submission.
- No approval by inactive, revoked, wrong-center or stale-role user. Revalidate at action time.
- Unauthorized API calls, guessed IDs, forged tenant IDs, repeated actions, race conditions, stale business revisions and missing approvers fail safely.
- Record real actor, subject employee, reason, original and resulting states, time and workflow version. Audit logs are immutable or append-only.

## 5. Ant Design 5 V1 UI

Only three screens:
1. **Approval Configuration**: process, scope, version, submission policy, ordered levels with assignment mode selector, specific user picker, role and scope selectors, exact recipient preview, add/remove/reorder, validation, draft/publish, preview. Prefer AntD Form/Form.List, Select, Steps/List, Drawer and ConfigProvider tokens. Drag reorder optional if existing sortable dependency exists; otherwise use move up/down controls. Do not add dnd-kit without approval.
2. **My Approvals**: assigned tasks, scoped filters, status, safe summaries and links.
3. **Approval Detail**: subject, actual submitter, on-behalf reason, progress, audit timeline, approve/reject actions and permission-aware details.

Desktop-first but responsive, accessible keyboard controls, loading/error/empty states, no duplicate notifications, and no leaking confidential fields.

## 6. Test and regression plan

**Baseline:** run existing build, lint, typecheck, unit/integration tests where available. Record exact commands, pass/fail/skip counts, environment limitations. Preserve old tests.

**Required V1 tests:**
- Tenant default, center override, missing/ambiguous binding, version pinning and publish validation.
- Employee self-submit, no-account proxy submit, verified cutoff/unavailable proxy submit, unauthorized proxy, required reason, offboarding and no fabricated user identity.
- Manager -> Accountant Manager/Leader -> Director order; specific-user selection, role scoped to Center A, organizational resolver, no Center B tasks or notifications; cannot skip; multiple role candidates ANY_ONE; no-self-approval with proxy submitter; missing eligible accountant -> blocked.
- Reject, resubmit, revision mismatch, reopened month, cutoff behavior and no duplicate active instance.
- Concurrent approve, duplicate request, retries, callback failure and recovery, idempotent notification/audit.
- Cross-tenant and cross-center IDOR tests, wrong role, revoked role, confidential amount redaction, direct API authorization.
- Existing Timesheet submit/finalize/reopen/cutoff behavior and notification deep links; Payroll approve/pay/KPI and audit tests unchanged.
- UI permissions, keyboard accessibility, responsive, form validation and basic E2E.

If DB-specific tests cannot run, explicitly report them as unverified and block production rollout until executed in an appropriate environment.

## 7. Rollout and compatibility

- Feature flag per tenant and optionally center, **off by default**.
- Shadow/dry-run selection and resolver tests before enforcing new approvals; do not create duplicate business effects.
- No retroactive workflow creation for historical finalized months by default.
- Clear cutover rules for existing in-flight Timesheet submissions; no mixed old/new approval on one record without explicit migration plan.
- Document rollback: disable new submissions through engine, preserve history, safely finish or resolve in-flight instances, avoid reverting schema with live data.
- Do not auto-migrate existing permissions, handlers, data or notifications.

## 8. Gated delivery phases

**Gate A — discovery/design ONLY (START NOW)**
- Inspect code and tests; capture current behavior and regression baseline.
- Produce architecture, state transition matrix, permission matrix, DB proposal, Timesheet adapter mapping, migration/feature-flag strategy, risk list and unresolved decisions.
- Create documentation under `docs/architecture/approval-management-v1/` only.
- **STOP and request explicit architecture approval.** No source changes, migrations or packages.

**Gate B — core (only after approval)**
- Implement definitions, versioning, bindings, submission policy, resolver, runtime, audit integration and tests behind disabled flag.
- STOP for acceptance.

**Gate C — Timesheet adapter (only after approval)**
- Integrate without replacing legacy handlers blindly. Test all Timesheet invariants, proxy, rejection, concurrency and side effects. STOP.

**Gate D — AntD 5 UI (only after approval)**
- Build three screens, reuse existing components and permissions. Visual/functional QA. STOP.

**Gate E — controlled rollout (only after approval)**
- Staging verification, role-based acceptance, migration/cutover plan, feature-flag enablement for pilot, monitoring and rollback. STOP.

Payroll/Class are NOT implemented in V1. Demonstrate future adapter onboarding only in documentation.

## 9. Gate A deliverables

Create:
- `01-current-behavior-inventory.md` (verified paths, handlers, permissions, side effects, tests)
- `02-v1-architecture.md` (boundaries, adapter contracts, scope and extensibility)
- `03-state-transitions.md` (Timesheet vs approval states, reject/resubmit/reopen)
- `04-data-model.md` (proposed schema, constraints, versioning, migration)
- `05-permission-matrix.md` (tenant/center, submit-on-behalf, SoD, audit visibility)
- `06-integration-and-rollout.md` (legacy compatibility, flags, notifications, outbox, rollback)
- `07-test-matrix.md` (baseline and regression tests)
- `08-open-decisions.md` (choices requiring explicit business approval)

Open decisions MUST include: default single assignee versus explicit candidate pool; how to select a specific approver when a role has several members; reassignment ownership; notification recipient and visibility rules; precise cutoff/proxy policy; who determines employee unavailability; whether existing month submit triggers new approval; exact meaning of 'finalized'; resubmit restart semantics; missing approver resolution; whether approvers can approve for their own center; policy for edited/reopened months and payroll impact; whether director is tenant-wide; when to notify subject vs proxy.

Every assertion about current code must include exact file path and symbol. Distinguish VERIFIED, ASSUMED and UNKNOWN. Recommend minimal changes and list protected files/behaviors.

## 10. First instruction to execute

**Execute Gate A only.** Read actual repository, run safe read-only checks and existing tests if feasible, write only the eight architecture documents, summarize findings and conflicts, then state:

**STOP — Awaiting Approval Management V1 architecture approval.**

Do not implement code, add migrations, change permissions, alter notifications, install dependencies, or enable feature flags yet.
