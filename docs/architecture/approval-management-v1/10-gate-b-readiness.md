# 10 — Gate B readiness (for explicit Gate B approval)

Status: **awaiting explicit Gate B approval.** Nothing has been implemented. This document is authoritative for Gate B and supersedes doc 09 §2–§3 wherever they differ.

## 1. Final database assessment (summary of doc 04)

| | Tables |
|---|---|
| **Gate B creates (9)** | `ApprovalProcessSettings`, `ApprovalDefinitions`, `ApprovalDefinitionVersions`, `ApprovalLevels`, `ApprovalInstances`, `ApprovalInstanceUnits`, `ApprovalTasks`, `ApprovalTaskCandidates`, `ApprovalActions` |
| **Gate C creates (1)** | `ApprovalShadowRuns` (written only by the Timesheet Shadow hook) |
| **Not created (3)** | `ApprovalLevelUsers` → merged into `ApprovalLevels.UserIds` (an immutable ordered list); `ApprovalAttempts` → merged into `ApprovalInstances` (one row per attempt, `AttemptNo`, `PreviousInstanceId`); `ApprovalNotificationDeliveries` → replaced by unique event rows (`ApprovalTaskCandidates.NotifiedAt`, unique `ApprovalActions.IdempotencyKey`) |
| **Reused, unchanged** | `AuditEntries` (via `IAuditTrail`), `Notifications` (via `INotificationService`), tenant isolation, the unit of work and `ICommitCheck` |
| **Existing tables changed** | **none** |

The per-table purpose, necessity, reuse, relationships and deferral analysis is in doc 04 §1.

## 2. Dependency review

### 2.1 Business (Core.Platform), the project-reference graph

```text
BuildingBlocks, SharedKernel, Domain          (unchanged)
        ▲
Approval  ──(references only the three above; no module)       NEW, Gate B
        ▲
Timesheet ──► Approval (Contracts only)                         NEW edge, Gate C
Timesheet ──► Payroll, Classroom, Student, Organization, WorkSchedule   (unchanged)
Payroll   ──► Classroom                                         (unchanged; B2 adds a method to Payroll's OWN port,
                                                                 implemented by Timesheet: no new edge)
Infrastructure ──► BuildingBlocks, SharedKernel, Domain         (unchanged; still references no module)
Host (Core.Platform) ──► Approval                               NEW reference, for AddApprovalModule()
```

- **No cycle.** Approval never references Timesheet, Payroll or any module, so Approval Core stays independent of Timesheet (Q5).
- Business behavior reaches Approval only through the port `IApprovalBusinessAdapter`, which Approval declares and the owner implements (guide rule 4).
- **No new packages.** `Approval.csproj` uses exactly the packages of `Modules/Audit/Audit.csproj`: MediatR 12.5.0, FluentValidation 12.0.0, EF Core 8.0.16, DI abstractions.
- Users, roles and units come only from `IUserDirectory`; Approval never reads auth tables (guide rule 6).

### 2.2 Auth (Identity.Auth)
- Core → Auth over HTTP only. Gate B adds **one optional query parameter** (`orgUnitId` together with `roles`) to `GET /internal/directory/tenants/{t}/users`.
- Every existing request shape and response is unchanged: `?roles=` without `orgUnitId` keeps today's result, pinned by a new regression test.
- No Flyway migration, no new table, no change to `holdersOf`, `contextFor`, the admin APIs or the tokens.
- Auth → Core: only the catalog JSON copy (`src/main/resources/authz/core-platform-catalog.json`), synced at startup.

### 2.3 UI (timesheet-management)
- **No UI change in Gate B.** In Gate D, the feature `approval` depends on `@/shared/*`, `@/features/auth` (`useAuth`), `@/features/organization` (`OrgUnitTreeSelect`, exported) and `@/features/profile` (`UserBadge`).
- The role and user pickers call **new Core endpoints** (§3, `GET api/Approval/Roles`, `GET api/Approval/EligibleUsers`), not the Auth admin API. The non-exported `tenantAdminApi` is never deep-imported, and the server filters the lists.
- No new npm dependency (move up/down, no drag-and-drop).

### 2.4 Permissions and existing roles (Q5: "no automatic grants")
- `CatalogSynchronizer.sync` **never creates `RolePermissions`** (V, `Auth:.../authz/CatalogSynchronizer.java`, class doc). No ordinary role receives the new codes.
- **One existing rule must be confirmed (G1):**
  - Each tenant's system role `ADMIN` holds every active tenant-scope code by design (`AuthorizationContextService.contextFor` → `allTenantPermissions()`, decided in authz Phase 3).
  - So ADMIN holders can open the Approval screens and configure, publish or enable once the codes exist. This is how every module works today, and it matches spec §4 ("Tenant Admin … may publish").
  - ADMIN is **never an implicit approver**: the resolver calls the directory with `includeAdministrators:false`, so ADMIN users are candidates only if explicitly configured, and separation of duties still applies.
  - Nothing can be enabled in Gate B anyway: no process is registered (§3).

## 3. Gate B scope

**In scope**, everything behind "no registered process ⇒ nothing can run in production":
1. Module `Approval`: catalog with 8 codes (`ACCESS`, `DEFINITION_VIEW`, `DEFINITION_MANAGE`, `DEFINITION_PUBLISH`, `PROCESS_ENABLE`, `TASK_ACT`, `MONITOR_VIEW`, `TASK_MANAGE`), each used by an endpoint.
2. Definitions: create; save draft (levels with add/remove/reorder, all three assignment modes, scope and selection policies, submission policy); copy published → draft; publish (full validation, doc 02 §3.1); retire. Version pinning. Optimistic concurrency.
3. Settings: get/set the mode per (process, tenant/unit, period). Refused for an unregistered process type, so **in Gate B every request to enable is refused**.
4. Resolver: SPECIFIC_USER, SCOPED_ROLE (through the new directory filter), the registered resolver `NEAREST_UNIT_HOLDERS`; scope intersection over involved units; selection policies; separation of duties; `NeedsAssignment` reasons; action-time revalidation.
5. Runtime (`IApprovalRequests`, called only by adapters):
   - start
   - approve / reject (tasks)
   - assign / reassign / set units (manual, Q4 rules)
   - retry apply, reject back, cancel, invalidate
   - idempotency keys, version tokens, the unique active key
   - one `CompleteAsync` per request
6. Notices: `APPROVAL_TASK_ASSIGNED`, `APPROVAL_REJECTED`, `APPROVAL_NEEDS_ASSIGNMENT`, `APPROVAL_APPLY_FAILED`, `APPROVAL_SUBMITTED_ON_BEHALF`; in-app only; exact candidates; deduped by event rows. The constants and texts live in `ApprovalMessages`.
7. Audit: one `IAuditTrail` line per action; multi-center lines have no unit (Q3).
8. Queries:
   - definitions; version detail
   - **simulate** (doc 05 §4)
   - roles picker; eligible-users picker (holders of `TASK_ACT` in a given unit or tenant-wide, server-filtered)
   - my tasks (inbox); instance detail (candidates, subject, submitter, history; 404 for others)
   - monitor list (every involved unit in scope)
9. `IUserDirectory.GetByRolesInUnitAsync` + `AuthServiceUserDirectory`. The default implementation **throws** (fail-closed → 503), never a tenant-wide fallback.
10. Auth: the `roles` + `orgUnitId` directory filter.
11. Migration `AddApproval` (9 tables) + deploy script + rollback script + schema reference; catalog export (both copies).
12. Tests (§5); docs (dev guide, module boundaries, architecture docs).

**Out of scope for Gate B** (later gates, each with its own approval):
- the Timesheet adapter, submit / on-behalf / finalize / reopen hooks, `TIMESHEET.SUBMIT_ON_BEHALF`, the finalizer extraction
- the Payroll B2 change, `ApprovalShadowRuns` (Gate C)
- all UI (Gate D)
- enabling anything, or the pilot (Gate E)

## 4. Exact files expected to change in Gate B

✚ new · ✎ modified. Paths are relative to each repository root.

### Core.Platform

| ✚/✎ | Path |
|---|---|
| ✚ | `Modules/Approval/Approval.csproj` |
| ✚ | `Modules/Approval/Authorization/ApprovalAuthorizationCatalog.cs` |
| ✚ | `Modules/Approval/Contracts/IApprovalBusinessAdapter.cs`, `IApprovalProcess.cs`, `IApprovalRequests.cs`, `ApprovalSubject.cs`, `ApprovalSubmitContext.cs`, `ApprovalSnapshot.cs`, `ApprovalApplyCheck.cs`, `ApprovalOutcome.cs`, `ApprovalBusinessLink.cs`, `ApprovalStartResult.cs` |
| ✚ | `Modules/Approval/Api/ApprovalDefinitionsController.cs`, `ApprovalSettingsController.cs`, `ApprovalTasksController.cs`, `ApprovalMonitorController.cs`, `ApprovalDirectoryController.cs` (roles and eligible users) |
| ✚ | `Modules/Approval/Application/Commands/` (each folder holds a command + handler): `CreateApprovalDefinition`, `SaveApprovalDraft`, `CopyApprovalVersion`, `PublishApprovalVersion`, `RetireApprovalVersion`, `SetApprovalProcessMode`, `ApproveApprovalTask`, `RejectApprovalTask`, `AssignApprovalTask`, `SetApprovalInstanceUnits`, `RetryApprovalApply`, `RejectBackApprovalInstance`, `CancelApprovalInstance` |
| ✚ | `Modules/Approval/Application/Queries/` (each folder holds a query + handler + result): `GetListApprovalDefinition`, `GetApprovalVersion`, `SimulateApprovalVersion`, `GetListApprovalProcessSetting`, `GetListApprovalRole`, `GetListApprovalEligibleUser`, `GetListMyApprovalTask`, `GetApprovalInstance`, `GetListApprovalMonitor` |
| ✚ | `Modules/Approval/Application/Validators/`: one `<Request>Validator.cs` per command and query above |
| ✚ | `Modules/Approval/Application/Services/`: `ApprovalRequests.cs`, `ApprovalRuntime.cs`, `ApprovalBindingSelector.cs`, `ApprovalModeResolver.cs`, `ApproverResolver.cs`, `ApprovalEligibility.cs`, `ApprovalSeparationOfDuties.cs`, `ApprovalPublishValidator.cs`, `ApprovalProcessRegistry.cs`, `IOrganizationalResolver.cs`, `NearestUnitHoldersResolver.cs`, `ApprovalNotifier.cs`, `ApprovalAuditLog.cs`, `ApprovalAuditActions.cs`, `ApprovalNoticeTypes.cs` |
| ✚ | `Modules/Approval/Application/Messages/ApprovalMessages.cs` |
| ✚ | `Modules/Approval/Infrastructure/ApprovalModule.cs` |
| ✚ | `SharedKernel/Domain/Entities/Approval/`: `ApprovalProcessSetting.cs`, `ApprovalDefinition.cs`, `ApprovalDefinitionVersion.cs`, `ApprovalLevel.cs`, `ApprovalInstance.cs`, `ApprovalInstanceUnit.cs`, `ApprovalTask.cs`, `ApprovalTaskCandidate.cs`, `ApprovalAction.cs` |
| ✚ | `SharedKernel/Enums/`: `ApprovalMode.cs`, `ApprovalVersionStatus.cs`, `ApprovalAssignmentMode.cs`, `ApprovalScopePolicy.cs`, `ApprovalSelectionPolicy.cs`, `ApprovalTieBreak.cs`, `ApprovalInstanceStatus.cs`, `ApprovalTaskStatus.cs`, `ApprovalActionKind.cs`, `ApprovalUnitSource.cs` |
| ✎ | `Domain/Repositories/IUnitOfWork.cs`, `Infrastructure/Repositories/UnitOfWork.cs`, `Infrastructure/Database/MySqlDBContext.cs` |
| ✚ | `Infrastructure/Migrations/<ts>_AddApproval.cs`, `<ts>_AddApproval.Designer.cs`; ✎ `Infrastructure/Migrations/MySqlDBContextModelSnapshot.cs` |
| ✚ | `database/deploy/<ts>_AddApproval.sql`, `docs/plans/04-approval-rollback.sql` |
| ✎ | `BuildingBlocks/Identity/IUserDirectory.cs`, `Infrastructure/Identity/AuthServiceUserDirectory.cs` |
| ✎ | `Core.Platform/Program.cs`, `Core.Platform/Core.Platform.csproj`, `Core.Platform.sln` |
| ✎ | `Tests/TimeSheetManagement.Tests/TimeSheetManagement.Tests.csproj`, `Tests/TimeSheetManagement.Tests/Architecture/ModuleBoundaryTests.cs` (9 owners), `Tests/TimeSheetManagement.Tests/Schema/live-schema.reference.txt` |
| ✚ | `Tests/TimeSheetManagement.Tests/Approval/`: `ApprovalTestDoubles.cs` (includes a test-only adapter), `ApprovalDefinitionTests.cs`, `ApprovalSettingsTests.cs`, `ApproverResolverTests.cs`, `ApprovalRuntimeTests.cs`, `ApprovalNotificationTests.cs`, `ApprovalAuditTests.cs`, `ApprovalPersistenceTests.cs` (EF), `ApprovalConcurrencyTests.cs` (MySQL), `ApprovalSecurityTests.cs` (API), `ApprovalArchitectureTests.cs` (append-only, no module references) |
| ✎ | `docs/authorization/catalog/core-platform-catalog.json` (generated by `CatalogExportTests`) |
| ✎ | `docs/ai/development-guide.md`, `docs/architecture.md`, `docs/reference/module-boundaries.md`, `docs/database.md` (if the migration list is kept there) |
| ✎ | `docs/architecture/approval-management-v1/*` (status) |

### Identity.Auth

| ✚/✎ | Path |
|---|---|
| ✎ | `auth-service/src/main/java/com/identity/auth/infrastructure/security/authz/DirectoryService.java` |
| ✎ | `auth-service/src/main/java/com/identity/auth/interfaces/rest/InternalDirectoryController.java` |
| ✎ | its messages class, **only if** a new validation text is needed |
| ✎ | `auth-service/src/main/resources/authz/core-platform-catalog.json` (copy of the Core export) |
| ✎ | `auth-service/src/test/java/com/identity/auth/security/InternalDirectoryTest.java`, `OrgUnitScopeTest.java` |

### timesheet-management

None in Gate B.

### Explicitly untouched in Gate B
- `Modules/Timesheet/**`, `Modules/Payroll/**`, `Modules/Classroom|Student|Organization|WorkSchedule|Audit|Notification/**`
- `Notifications` / `AuditEntries` schemas
- Auth Flyway migrations, `AuthorizationContextService`

## 5. Regression tests to run in Gate B

| Suite | Command | Must equal baseline |
|---|---|---|
| Core build | `dotnet build Core.Platform.sln` | 0 errors; no new warnings in new code |
| Core tests | `dotnet test Tests/TimeSheetManagement.Tests` | **every baseline test passes** (baseline 338 pass / 4 skip), plus the new tests |
| Catalog | `UPDATE_AUTHZ_CATALOG=1 dotnet test --filter CatalogExportTests`, then the normal run | the JSON is regenerated; `CatalogArchitectureTests` (one permission per endpoint; every action code used) pass |
| Boundaries | `ModuleBoundaryTests` (all 6) | the 9 new tables are owned by Approval; Approval references no module |
| Enforcement | `PhaseTwoEnforcementTests`, `HighRiskRollbackTests` (MySQL) | no new `[AuthenticatedEndpoint]`; high-risk endpoints are armed |
| Schema | `SchemaReconciliationTests` (MySQL) | it matches the new reference. **MySQL is unverified here** unless `TEST_MYSQL_CONNECTION`/Docker is available; reported as unverified, and a Gate E blocker |
| Migrations | `dotnet ef migrations has-pending-model-changes` | none |
| Auth | `./mvnw test` | baseline 196 / 0 fail / 12 skip, plus the new directory tests; `AuthServiceCatalogTest` passes with the new catalog copy |
| UI | `npx tsc --noEmit -p .`, `npm run lint`, `npm test` | unchanged: 105 pass (no UI change; run to prove it) |

New Gate B tests (ids from doc 07):
- T1–T6, T12 (MySQL), T13–T26, T34 (MySQL), T35–T39, T41, T42, T63–T66, T69
- plus, for Q4:
  - manual assign of an ineligible user → 403
  - manual assign without a reason → 400
  - the assignment writes an audit line
  - the pool grows only by the named user
- plus for G1: ADMIN is not a candidate unless configured.

Protected suites that must stay green: `TimesheetClosingHandlerTests`, `TimesheetLockRulesTests`, `TimesheetOwnershipTests`, `SessionCompletionTests`, `Payroll/*`, `Audit/*`, `WorkSchedule/*`, `Organization/*`, `TenantIsolationTests`, `UserReferenceBehaviorTests`.

## 6. Rollback strategy for Gate B

Gate B ships with **nothing able to run**: no process is registered, so the mode cannot be enabled and no instance can start.
- **Code:** revert the Gate B commits in Core and Auth. Both changes are additive, and no caller of existing contracts changes.
- **Catalog:**
  - Reverting the Core export and the Auth copy makes Auth's startup sync **deactivate** the APPROVAL codes. Grants made in the meantime stay as inactive rows and grant nothing (`CatalogSynchronizer` never deletes `RolePermissions`).
  - Recommended: do not grant APPROVAL codes to roles until Gate E.
- **Database:**
  - Run `docs/plans/04-approval-rollback.sql`. It drops the 9 tables only if all of them are empty, and refuses otherwise.
  - In Gate B they can only hold draft definitions and settings created by testers.
  - The EF migration history row is removed by the same script.
  - No existing table is touched, so nothing to restore.
- **Auth:** revert the commit. The `?roles=` contract is unchanged in either direction.
- **Verification after rollback:**
  - `dotnet build`, `dotnet test`, `./mvnw test` give the baseline counts
  - the structure-only check `information_schema.tables` has no `approval%` tables (the SQL is given to you to run)

## 7. Confirmations needed with the Gate B approval

| # | Item | Recommendation |
|---|---|---|
| **G1** | ADMIN (the tenant's system role) implicitly holds the new APPROVAL codes, by the existing RBAC rule; no other role gets them; ADMIN is never an implicit approver | accept (an existing rule; changing it would alter Auth for every module) |
| **G2** | The 3 table merges/drops of doc 04 §1 (LevelUsers, Attempts, NotificationDeliveries) | accept |
| **G3** | `ApprovalShadowRuns` created in Gate C, not Gate B | accept |
| **G4** | MySQL-backed tests may remain unverified on this machine; reported, and they block Gate E | accept, or provide `TEST_MYSQL_CONNECTION` for a disposable test database |
