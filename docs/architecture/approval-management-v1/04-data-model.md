# 04 — Data model: final database assessment

Status: **reviewed 2026-12-24 after the Q1–Q6 answers; awaiting Gate B approval.** No migration has been created.

Conventions (V, doc 01 §5):
- Entities derive from `BaseEntity` (`Guid Id`, `TenantId` stamped and filtered by `TenantIsolation`, `IsActive`, `CreatedBy`/`UpdatedBy`, `CreatedDate`/`UpdatedDate` in UTC).
- Table names are plural PascalCase; indexes start with `TenantId`.
- Every table is registered in `MySqlDBContext`, `IUnitOfWork`, `UnitOfWork` and `ModuleBoundaryTests.Owners` → `Approval`.
- MySQL: a unique index over a nullable column allows many NULLs. Where "no unit" must be unique, a non-null `ScopeKey` (`TENANT` or the unit id) is used.

## 1. Review of the 13 proposed tables

The question for each table was whether it has its own lifecycle, its own query path, or its own invariant. Tables were merged only where the data has none of these, never just to lower the count.

| # | Proposed table | Purpose | V1 required? | Existing infrastructure reusable? | Relationships | Verdict |
|---|---|---|---|---|---|---|
| 1 | ApprovalProcessSettings | Off/Shadow/Enforce switch per (tenant, process, tenant/unit) and period (D19) | **Yes**: every enforcement depends on it | **No**: there is no flag or tenant-settings mechanism (V, doc 01 §5); `appsettings` is not per tenant or per unit | standalone; read by the runtime and the adapter | **Keep (Gate B)** |
| 2 | ApprovalDefinitions | a binding: (process, tenant default or one unit) → the current published version | **Yes** | No | 1 → n Versions; `PublishedVersionId` → Versions | **Keep (Gate B)** |
| 3 | ApprovalDefinitionVersions | immutable versions (Draft/Published/Retired), submission policy | **Yes**: version pinning and immutability are explicit requirements | No | n → 1 Definition; 1 → n Levels; referenced by Instances | **Keep (Gate B)** |
| 4 | ApprovalLevels | ordered levels with assignment mode, scope, selection policy | **Yes** | No | n → 1 Version; copied into Tasks | **Keep (Gate B)** |
| 5 | ApprovalLevelUsers | the configured users of a SPECIFIC_USER level | the *data* is required; a separate table is not | — | n → 1 Level | **Merge** into `ApprovalLevels.UserIds`, an ordered list like `RoleCodes`. The list belongs to an immutable level, has no lifecycle of its own and is never queried alone. Order (the D2 tie-break) is the list order. Offboarding checks run at action time against the directory, not by searching levels. |
| 6 | ApprovalInstances | one approval request | **Yes** | No | n → 1 Version; 1 → n Units, Tasks, Actions | **Keep (Gate B)**, now carrying the attempt fields (#8) |
| 7 | ApprovalInstanceUnits | the involved centers captured at submit (D16) and how each was found | **Yes**: multi-center months are normal (user, 2026-12-24); scope checks and the monitor filter by unit | No (`TimesheetSubmissions` has no unit) | n → 1 Instance | **Keep (Gate B)**: a list column cannot be indexed for "requests of my centers" |
| 8 | ApprovalAttempts | one row per submission after a reject or cancel | the *data* is required; a separate table is not | — | n → 1 Instance | **Merge**: every resubmission creates a **new `ApprovalInstances` row** (`AttemptNo`, `PreviousInstanceId`). Each attempt ends terminally anyway (Rejected/Cancelled/Approved/Invalidated), so a separate parent row adds a second status machine without adding information. History is the chain of rows with the same `BusinessKey`; the active-request guard still holds (unique `ActiveKey`). |
| 9 | ApprovalTasks | the approval work of one level | **Yes** | No | n → 1 Instance; 1 → n Candidates | **Keep (Gate B)** |
| 10 | ApprovalTaskCandidates | the **exact recipient set**, its history (assign, reassign, revoke) and the inbox lookup | **Yes**: spec §2.5 requires it | No | n → 1 Task | **Keep (Gate B)**. It also carries `NotifiedAt` (see #12). |
| 11 | ApprovalActions | append-only history: separation of duties ("who approved earlier levels"), idempotency, timeline | **Yes** | **Partly**: `AuditEntries` remains the human change log (written too), but it cannot replace this table. Its text is truncated, it has no idempotency key or structured kind, other modules must not drive logic from it, and its visibility rules (`AUDIT.VIEW`) differ from who may see an approval | n → 1 Instance, n → 1 Task | **Keep (Gate B)** |
| 12 | ApprovalNotificationDeliveries | a dedupe ledger for notices | not as a table | **Yes**: one notice is sent per *event row* that is itself unique. A task notice is sent when a candidate row is added (`ApprovalTaskCandidates.NotifiedAt`, in the same transaction); a rejection or other outcome notice is sent with its `ApprovalActions` row (unique `IdempotencyKey`). A retry re-runs nothing (idempotent action) and re-resolution notifies only newly added candidates. `Notifications` (Notification module) stays unchanged. | — | **Drop**; tests T36/T25 assert no duplicates |
| 13 | ApprovalShadowRuns | evidence of Shadow mode (would-be resolution) without business effect | **Yes** for rollout (D19) | **No**: an audit line would look like a real change to auditors, and logs are not visible on the monitor screen | standalone | **Keep, but create in Gate C**, together with the Shadow hook in the Timesheet submit. Nothing writes it in Gate B. |

**Result:**
- **Gate B creates 9 tables:** #1, 2, 3, 4, 6, 7, 9, 10, 11.
- **Gate C adds 1 table:** #13.
- **3 tables are dropped** (#5, #8 merged; #12 replaced by unique event rows). Every requirement they carried is kept.

## 2. Final schema

### ApprovalProcessSettings (Gate B)

| Column | Type | Notes |
|---|---|---|
| ProcessType | varchar(60) | |
| ScopeKey | varchar(40) | `TENANT` or the unit id |
| OrgUnitId | char(36) null | |
| Mode | int | `Off=0`, `Shadow=1`, `Enforce=2` |
| EnabledFromYear / EnabledFromMonth | int null | required for Enforce |
| EnabledToYear / EnabledToMonth | int null | optional |
| Version | int | concurrency token |
| Unique | | `(TenantId, ProcessType, ScopeKey)` |

No row means Off. A unit row overrides the tenant row. Changes need `APPROVAL.PROCESS_ENABLE` and are audited. The process type must be registered (`IApprovalProcess`). In Gate B no process is registered, so **nothing can be enabled**.

### ApprovalDefinitions (Gate B)
ProcessType, ScopeKey, OrgUnitId null, Name varchar(150), PublishedVersionId null, Version (token). Unique `(TenantId, ProcessType, ScopeKey)`.

### ApprovalDefinitionVersions (Gate B)
- Columns: DefinitionId FK, VersionNo, Status (`Draft=1`/`Published=2`/`Retired=3`), AllowSelfSubmit, AllowOnBehalf (default false), OnBehalfReasonCodes varchar(100) (`UNAVAILABLE`, `OTHER`), OnBehalfRequiresNote (default true), PublishedAt/ById, RetiredAt, Version (token).
- Unique `(DefinitionId, VersionNo)`.

### ApprovalLevels (Gate B)
- Columns:
  - DefinitionVersionId FK, StepKey char(36), Order, Label varchar(100)
  - AssignmentMode (`SpecificUser=1`/`ScopedRole=2`/`OrganizationalResolver=3`)
  - **UserIds** varchar(400): an ordered list for SpecificUser, at most 10
  - RoleCodes varchar(300): tenant role codes chosen in the editor (data)
  - ResolverCode varchar(60) null
  - ScopePolicy (`RequestUnit=1`/`SpecificUnit=2`/`Tenant=3`), ScopeOrgUnitId null
  - SelectionPolicy (`AssignedSingle=1`/`CandidatePoolAnyOne=2`), TieBreak (`None=0`/`ConfiguredOrder=1`), PoolCap (default 10)
- Unique `(DefinitionVersionId, Order)` and `(DefinitionVersionId, StepKey)`.

### ApprovalInstances (Gate B), one row per submission attempt

| Column | Type | Notes |
|---|---|---|
| ProcessType | varchar(60) | |
| BusinessKey | varchar(120) | adapter-built, e.g. `TS:{teacherUserId}:2026-12` |
| AttemptNo | int | 1, 2, … per BusinessKey |
| PreviousInstanceId | char(36) null | the attempt before this one |
| ActiveKey | varchar(200) null | `ProcessType|BusinessKey` while InProgress/NeedsAssignment/ApplyFailed; NULL otherwise |
| Status | int | InProgress, NeedsAssignment, ApplyFailed, Approved, Rejected, Cancelled, Invalidated |
| SubjectUserId / SubjectEmployeeId | char(36) null | never fabricated |
| SubmittedByUserId | char(36) | the real actor |
| SubmittedOnBehalf / OnBehalfReasonCode / OnBehalfNote | | |
| SubmittedAt | datetime(6) | |
| Year / Month | int | |
| OrgUnitId | char(36) null | the single involved unit; null if several or unresolved |
| UnitCount | int | |
| DefinitionVersionId | FK | pinned |
| SnapshotJson | varchar(2000) | safe counts, **no money** |
| SnapshotRevision | varchar(64) | |
| Version | int | concurrency token |
| Unique | | **`(TenantId, ActiveKey)`**; `(TenantId, ProcessType, BusinessKey, AttemptNo)` |
| Indexes | | `(TenantId, Status)`, `(TenantId, Year, Month)` |

### ApprovalInstanceUnits (Gate B)
- Columns: InstanceId FK, OrgUnitId, Source (`Sessions=1`/`Assignment=2`/`Manual=3`), SetByUserId null, Reason varchar(500) null (required for Manual).
- Unique `(InstanceId, OrgUnitId)`; index `(TenantId, OrgUnitId)`.

### ApprovalTasks (Gate B)
- Columns: InstanceId FK, StepKey, LevelOrder, LevelLabel, Status (Pending, NeedsAssignment, Approved, Rejected, Cancelled), AssigneeUserId null, ResolutionSnapshot varchar(2000) (ids and reason codes only), NeedsAssignmentReason varchar(40) null, Version (token).
- Unique `(InstanceId, LevelOrder)`.

### ApprovalTaskCandidates (Gate B)
- Columns: TaskId FK, UserId, IsCurrent, AddedAt/AddedByUserId (null = resolver), AddReason varchar(500) null (required for manual assign), RemovedAt/RemovedByUserId/RemovedReason, **NotifiedAt** null.
- Index `(TenantId, UserId, IsCurrent)` for the inbox.
- Unique `(TaskId, UserId, AddedAt)`.

### ApprovalActions (Gate B), append-only
- Columns: InstanceId FK, TaskId null, Kind, ActorUserId null (system), FromStatus/ToStatus, Reason varchar(500) null, DefinitionVersionId, IdempotencyKey varchar(80), OccurredAt.
- Unique `(TenantId, IdempotencyKey)`; index `(InstanceId, OccurredAt)`.

### ApprovalShadowRuns (Gate C)
ProcessType, BusinessKey, Year, Month, DefinitionVersionId null, UnitIds varchar(400), ResolutionJson varchar(4000), OccurredAt. Index `(TenantId, ProcessType, Year, Month)`.

## 3. Invariants carried by the schema

- **One active request** per (tenant, process, business record): unique `ActiveKey`.
- **One task per level per attempt:** unique `(InstanceId, LevelOrder)`.
- **No double advance:** the `Version` token on Task and Instance, plus a unique `IdempotencyKey`.
- **Exact recipients:** only `ApprovalTaskCandidates.IsCurrent` rows get inbox access and notices.
- **Version pinning:** `DefinitionVersionId` on each instance; Published and Retired versions are never edited (handler refusal + token).
- **Append-only:** no update or delete path for `ApprovalActions`, checked by an architecture test (Gate B).
- **No money** in `SnapshotJson`, `ResolutionSnapshot`, task labels, notices or audit text (asserted by tests).

## 4. Audit

Every action also writes one `IAuditTrail` line: Module `APPROVAL`, EntityType `ApprovalInstance`, EntityKey = instance id, Action = kind, Before/After status, Reason, `SubjectEmployeeId` when known.
- `OrgUnitId` = the instance's single unit.
- **A multi-center or unresolved instance gets a null unit**, so only tenant-wide `AUDIT.VIEW` holders see it (Q3).
- Summaries contain the display name, the month and the level label only; no counts per center and no amounts.

## 5. Migration and rollback

- Gate B: one migration `AddApproval` (9 tables), purely additive, with no change to existing tables, no backfill and no seed.
- Gate C: one migration `AddApprovalShadowRuns`, plus the B2 Payroll change, which needs **no schema change** (DTO and port only).
- Each migration gets a deploy script `database/deploy/<id>_<Name>.sql` (idempotent) and an update to `live-schema.reference.txt`.
- Rollback script `docs/plans/04-approval-rollback.sql`: it drops the tables only when they are empty (checked first). With live rows, the rollback is the mode switch (doc 10 §6); the schema is never reverted.
