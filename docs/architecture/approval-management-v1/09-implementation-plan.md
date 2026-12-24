# 09 — Implementation plan (for final architecture approval)

Status: **plan only.** No source, migration, permission or package has been changed. Each gate (B, C, D, E) is implemented only after its own explicit approval, and stops for acceptance.

> **Updated 2026-12-24:** Q1 = B2 is decided, so the Payroll and UI files marked "only if B2" are now in scope for Gate C/D. The table review (doc 04 §1) **supersedes** the table and entity lists below: 9 tables in Gate B, `ApprovalShadowRuns` in Gate C, and `ApprovalLevelUsers`/`ApprovalAttempts`/`ApprovalNotificationDeliveries` are not created. **The authoritative Gate B scope, file list, tests and rollback are in `10-gate-b-readiness.md`.**

The decisions are in doc 08 §1 (final decision matrix) and the regression tests in doc 07 (§2 protected, §3–4 new).

## 1. Impact assessment

| Project | What changes | What does not change | Risk |
|---|---|---|---|
| **Business (Core)** | A new module `Approval` (13 tables, 1 migration). Timesheet: submit hook, new on-behalf command, finalizer extraction, reopen hook, finalize guard, payroll-readiness hold (D8), additive `MonthStatusDto.Approval`. `IUserDirectory`: one default method. | Payroll source (unless Q1 = B2); Classroom, Student, Organization, WorkSchedule, Audit, Notification modules; all existing endpoints, payloads, permission codes, notification codes, `TimesheetLockRules`, `TimesheetLockGuard` | Medium: the Finalize extraction (mitigated by identical-output tests); the D8 hold (mitigated by T47–T53) |
| **Auth** | `DirectoryService.usersWithRoles` + `InternalDirectoryController`: optional `orgUnitId` with `roles`; tests. Catalog JSON copy refreshed (new APPROVAL + one TIMESHEET code). | No Flyway migration, no new table, no change to `holdersOf`/`contextFor`, `?roles=` without a unit is unchanged, no admin API change | Low |
| **UI** | New feature `approval` (page `/approvals`, 3 sections, Drawer detail), menu group "Phê duyệt", the notification allow-list gains `/approvals`, `NEVER_CACHE` gains `/Approval`, page guide, a teacher banner shows approval progress (additive), on-behalf submit button in the closing admin modal (only when allowed) | Existing pages, the month deep link (`openMonth.ts`), `PayrollReportPage` (unless Q1 = B2), theme, no new dependency | Low |
| **Data** | Additive tables only; no backfill; no change to existing rows | Historical months, payments, audit lines | Low |

## 2. Expected source-file changes (exact paths; ✚ new, ✎ modified)

### Gate B: core engine (Business + Auth), behind Mode Off

**Core.Platform**
- ✚ `Modules/Approval/Approval.csproj`, referencing BuildingBlocks, SharedKernel and Domain (no module)
- ✚ `Modules/Approval/Authorization/ApprovalAuthorizationCatalog.cs`, with codes `ACCESS`, `DEFINITION_VIEW`, `DEFINITION_MANAGE`, `DEFINITION_PUBLISH`, `PROCESS_ENABLE`, `TASK_ACT`, `MONITOR_VIEW`, `TASK_MANAGE`
- ✚ `Modules/Approval/Contracts/`:
  - `IApprovalBusinessAdapter.cs`, `IApprovalProcess.cs`, `IApprovalRequests.cs`
  - `ApprovalSubject.cs`, `ApprovalSubmitContext.cs`, `ApprovalSnapshot.cs`, `ApprovalApplyCheck.cs`, `ApprovalOutcome.cs`, `ApprovalBusinessLink.cs`, `ApprovalMode.cs`
- ✚ `Modules/Approval/Api/`:
  - `ApprovalDefinitionsController.cs` (`api/Approval/Definitions`)
  - `ApprovalSettingsController.cs` (`api/Approval/Settings`)
  - `ApprovalTasksController.cs` (`api/Approval/Tasks`: inbox, detail, approve, reject)
  - `ApprovalMonitorController.cs` (`api/Approval/Monitor`: list, shadow runs, admin actions)
- ✚ `Modules/Approval/Application/Commands/`:
  - `CreateApprovalDefinition`, `SaveApprovalDraft`, `PublishApprovalVersion`, `RetireApprovalVersion`, `SetApprovalProcessMode`
  - `ApproveApprovalTask`, `RejectApprovalTask`
  - `AssignApprovalTask`, `SetApprovalInstanceUnits`, `RetryApprovalApply`, `RejectBackApprovalInstance`, `CancelApprovalInstance`
  - one folder each: command + handler
- ✚ `Modules/Approval/Application/Queries/`:
  - `GetListApprovalDefinition`, `GetApprovalDefinition`, `SimulateApprovalVersion`, `GetApprovalSettings`
  - `GetListMyApprovalTask`, `GetApprovalInstance`, `GetListApprovalMonitor`, `GetListApprovalShadowRun`
- ✚ `Modules/Approval/Application/Validators/`: one validator per command and query
- ✚ `Modules/Approval/Application/Services/`:
  - `ApprovalRequests.cs` (implements `IApprovalRequests`)
  - `ApprovalBindingSelector.cs`, `ApproverResolver.cs`, `ApprovalSeparationOfDuties.cs`, `ApprovalPublishValidator.cs`, `ApprovalRuntime.cs`
  - `ApprovalNotifier.cs` (dedupe ledger), `ApprovalAuditLog.cs`, `ApprovalAuditActions.cs`
  - `NearestUnitHoldersResolver.cs`, `IOrganizationalResolver.cs`
- ✚ `Modules/Approval/Application/Messages/ApprovalMessages.cs`: all Vietnamese texts and notification type constants
- ✚ `Modules/Approval/Infrastructure/ApprovalModule.cs`: `AddApprovalModule()`, catalog, services
- ✚ `SharedKernel/Domain/Entities/Approval/`:
  - `ApprovalProcessSetting.cs`, `ApprovalDefinition.cs`, `ApprovalDefinitionVersion.cs`, `ApprovalLevel.cs`, `ApprovalLevelUser.cs`
  - `ApprovalInstance.cs`, `ApprovalInstanceUnit.cs`, `ApprovalAttempt.cs`, `ApprovalTask.cs`, `ApprovalTaskCandidate.cs`
  - `ApprovalAction.cs`, `ApprovalNotificationDelivery.cs`, `ApprovalShadowRun.cs`
- ✚ `SharedKernel/Enums/`: `ApprovalMode.cs`, `ApprovalVersionStatus.cs`, `ApprovalAssignmentMode.cs`, `ApprovalScopePolicy.cs`, `ApprovalSelectionPolicy.cs`, `ApprovalInstanceStatus.cs`, `ApprovalTaskStatus.cs`, `ApprovalActionKind.cs`
- ✎ `Domain/Repositories/IUnitOfWork.cs`, `Infrastructure/Repositories/UnitOfWork.cs`, `Infrastructure/Database/MySqlDBContext.cs`: DbSets, indexes, concurrency tokens
- ✚ `Infrastructure/Migrations/<timestamp>_AddApproval.cs` (+ Designer), ✎ `Infrastructure/Migrations/MySqlDBContextModelSnapshot.cs`
- ✚ `database/deploy/<timestamp>_AddApproval.sql`, ✚ `docs/plans/04-approval-rollback.sql`
- ✎ `BuildingBlocks/Identity/IUserDirectory.cs`: the default method `GetByRolesInUnitAsync`
- ✎ `Infrastructure/Identity/AuthServiceUserDirectory.cs`: its implementation
- ✎ `Core.Platform/Program.cs` (`.AddApprovalModule()`), `Core.Platform/Core.Platform.csproj`, `Core.Platform.sln`
- ✎ `Tests/TimeSheetManagement.Tests/TimeSheetManagement.Tests.csproj`
- ✎ `Tests/TimeSheetManagement.Tests/Architecture/ModuleBoundaryTests.cs`: Owners for the 13 tables → Approval
- ✎ `Tests/TimeSheetManagement.Tests/Schema/live-schema.reference.txt`
- ✎ `docs/authorization/catalog/core-platform-catalog.json`, regenerated by `CatalogExportTests`, never by hand
- ✚ `Tests/TimeSheetManagement.Tests/Approval/`: `ApprovalTestDoubles.cs`, `ApprovalDefinitionTests.cs`, `ApproverResolverTests.cs`, `ApprovalRuntimeTests.cs`, `ApprovalConcurrencyTests.cs` (MySQL), `ApprovalSecurityTests.cs` (API)
- ✎ docs: `docs/ai/development-guide.md` + `docs/architecture.md`, `docs/reference/module-boundaries.md` (new module, new edge Timesheet → Approval)

**Identity.Auth**
- ✎ `auth-service/src/main/java/com/identity/auth/infrastructure/security/authz/DirectoryService.java`: role holders in a unit
- ✎ `auth-service/src/main/java/com/identity/auth/interfaces/rest/InternalDirectoryController.java`: accept `orgUnitId` with `roles`
- ✎ the messages class next to it, if a new validation text is needed
- ✎ `auth-service/src/main/resources/authz/core-platform-catalog.json`: the copy of Core's export
- ✎ `auth-service/src/test/java/com/identity/auth/security/InternalDirectoryTest.java`, `OrgUnitScopeTest.java`

### Gate C: Timesheet adapter (Business)

- ✚ `Modules/Timesheet/Application/Services/TimesheetMonthApprovalAdapter.cs` (implements `IApprovalBusinessAdapter`), `TimesheetMonthApprovalProcess.cs` (implements `IApprovalProcess`), `TimesheetMonthFinalizer.cs`, `TimesheetApprovalUnits.cs` (the D16 involved-unit rules)
- ✎ `Modules/Timesheet/Application/Commands/FinalizeTimesheetMonth/FinalizeTimesheetMonthCommandHandler.cs`: delegates to the finalizer; refuses when an instance is active (D7)
- ✎ `Modules/Timesheet/Application/Commands/SubmitTimesheetMonth/SubmitTimesheetMonthCommandHandler.cs`: mode check; Enforce → start instance, skip broadcast; Shadow → shadow run
- ✚ `Modules/Timesheet/Application/Commands/SubmitTimesheetMonthOnBehalf/` (command + handler), ✚ `Application/Validators/SubmitTimesheetMonthOnBehalfCommandValidator.cs`
- ✎ `Modules/Timesheet/Application/Commands/ReopenTimesheetMonth/ReopenTimesheetMonthCommandHandler.cs`: cancel or invalidate
- ✎ `Modules/Timesheet/Application/Services/PayrollTimesheetSource.cs`: D8 hold (B1), or a new method (B2)
- ✎ `Modules/Timesheet/Application/Services/TimesheetClosing.cs` + `Modules/Timesheet/Contracts/MonthStatusDto.cs`: an additive `Approval` field
- ✎ `Modules/Timesheet/Api/TimesheetClosingController.cs`: one new action `submit-on-behalf`
- ✎ `Modules/Timesheet/Authorization/TimesheetAuthorizationCatalog.cs`: `SUBMIT_ON_BEHALF`
- ✎ `Modules/Timesheet/Application/Messages/TimesheetMessages.cs`, `Modules/Timesheet/Infrastructure/TimesheetModule.cs`, `Modules/Timesheet/Timesheet.csproj` (reference `Approval`)
- **Only if Q1 = B2:**
  - ✎ `Modules/Payroll/Contracts/IPayrollTimesheetSource.cs`
  - ✎ `Modules/Payroll/Application/Commands/ApprovePayroll/ApprovePayrollCommandHandler.cs`
  - ✎ `Modules/Payroll/Application/Queries/GetPayrollReport/GetPayrollReportQueryHandler.cs`
  - ✎ the `PayrollReportRowDTO` file
  - ✎ `Tests/.../Payroll/PayrollTestDoubles.cs`
- ✚ `Tests/TimeSheetManagement.Tests/Approval/TimesheetMonthApprovalTests.cs`, `TimesheetApprovalPayrollHoldTests.cs`; ✎ `TimesheetClosingHandlerTests.cs` (additive mode-Off assertions only)
- ✎ the catalog JSON (both copies)

### Gate D: UI

- ✚ `src/app/(app)/approvals/page.tsx`
- ✚ `src/features/approval/`:
  - `api/approvalApi.ts`
  - `model/{messages.ts, approvalModel.ts, approvalModel.test.ts, levelEditor.ts, levelEditor.test.ts}`
  - `hooks/{useMyApprovals.ts, useApprovalDefinitions.ts, useApprovalMonitor.ts}`
  - `components/{ApprovalInbox.tsx, ApprovalDetailDrawer.tsx, ApprovalTimeline.tsx, DefinitionEditor.tsx, LevelEditorCard.tsx, ResolvedApproversPreview.tsx, ProcessModePanel.tsx, ApprovalMonitor.tsx}`
  - `pages/ApprovalsPage.tsx`
  - `index.ts`
- ✎ `src/layout/AppShell.tsx` (`NAV_GROUPS` "Phê duyệt" + `NAV_ITEMS`), `src/layout/routeModules.ts`
- ✎ `src/features/notification/model/notificationTarget.ts` (+ ✎ `notificationTarget.test.ts`)
- ✎ `src/shared/api/http.ts` (`NEVER_CACHE` += `/Approval`)
- ✎ `src/shared/guides/pageGuides.ts` (guide `approvals`)
- ✎ `src/features/timesheet/api/closingApi.ts`, `components/MonthClosingBanner.tsx` (approval progress), `components/MonthClosingAdminModal.tsx` (the on-behalf action)
- ✎ `docs/ai/development-guide.md` + the Vietnamese docs (route table)
- **Only if Q1 = B2:** ✎ `src/features/finance/api/financeApi.ts`, `pages/PayrollReportPage.tsx` (the "Đang trong luồng duyệt" tag)

### Gate E: rollout

No source change. SQL is given to you to run on a copy for checks (structure only from Claude). Settings are changed through the screen.

## 3. Database migration plan

1. Gate B: `dotnet ef migrations add AddApproval --project Infrastructure --startup-project Core.Platform`.
   - 13 new tables (doc 04), each with `TenantId` and tenant-leading indexes.ik 
   - Unique keys:
     - `ApprovalInstances (TenantId, ActiveKey)`
     - `ApprovalActions (TenantId, IdempotencyKey)`
     - `ApprovalNotificationDeliveries (TenantId, DedupeKey)`
     - `ApprovalDefinitions (TenantId, ProcessType, ScopeKey)`
     - `ApprovalProcessSettings (TenantId, ProcessType, ScopeKey)`
     - `ApprovalDefinitionVersions (DefinitionId, VersionNo)`
     - `ApprovalLevels (DefinitionVersionId, Order|StepKey)`
     - `ApprovalTasks (AttemptId, LevelOrder)`
     - `ApprovalInstanceUnits (InstanceId, OrgUnitId)`
   - Concurrency tokens: `Version` on Settings, Definitions, Versions, Instances, Tasks.
   - Collation consistent with the recent migrations (see `docs/reference/schema-reconciliation.md`).
2. Review the generated migration. Run `dotnet ef migrations has-pending-model-changes`.
3. `dotnet ef migrations script 20261223100833_AddAudit <id>_AddApproval --idempotent` → `database/deploy/<id>_AddApproval.sql`, with a header (what, why, re-runnable, verify).
4. Update `live-schema.reference.txt` (structure only). `SchemaReconciliationTests` must pass on MySQL; it is unverified here and is a Gate E blocker.
5. Rollback script `docs/plans/04-approval-rollback.sql`:
   - It drops the 13 tables **only if they hold no rows** (it checks first, in the style of `03-audit-notification-rollback.sql`).
   - Otherwise it refuses and tells the operator to use the flag rollback.
6. No change to existing tables, no backfill, no seed. Default definitions are configured on the screen. An optional `database/setup/` script is possible later, but not part of V1.
7. Gate B, if the auth catalog copy changes: Auth's startup sync adds the codes. **No Flyway migration.**

## 4. Feature flag and rollback plan

**Enable** (Gate E, by `PROCESS_ENABLE`):
1. Publish the tenant default (and center overrides). The mode stays Off.
2. Simulate with real sample teachers.
3. **Shadow** for the pilot center for one closing cycle. Compare `ApprovalShadowRuns` with the actual finalizers.
4. **Enforce** with From = the next month.
5. Widen center by center.

Multi-center months enter Enforce only when **all** involved centers are Enforce.

**Rollback** (in order, each step reversible):
1. Mode → Off for the scope. New submissions take the legacy path at once. Existing records and history are untouched.
2. In-flight instances keep working, so they can be finished. An instance can also be cancelled by `TASK_MANAGE` with a reason, which sets the month to Reopened so the teacher resubmits on the legacy path.
3. The D8 hold ends automatically for cancelled or finished instances.
4. Code rollback is safe while the mode is Off everywhere, because the tables are additive and unused.
5. The schema is never reverted with live rows.
6. Permissions stay in the catalog; roles simply stop holding them.

Monitoring: counts of NeedsAssignment, ApplyFailed and Shadow differences on "Theo dõi phê duyệt".

## 5. Remaining blocking questions

| # | Question | Needed before |
|---|---|---|
| **Q1** | D8: **B1** (Payroll source untouched; held months show "Chưa submit" in the payroll report) or **B2** (honest "Đang trong luồng duyệt" label; a small additive Payroll change, an exception to spec §2.4)? | Gate C (it shapes Gate B contracts) |
| **Q2** | Level 1 today: create a center-manager role per center (SCOPED_ROLE), or SPECIFIC_USER per center override for now? | Gate E (configuration, not code) |
| **Q3** | A multi-center instance's audit lines with no unit (tenant-wide auditors only), as recommended? | Gate B |
| **Q4** | Manual unit resolution by `TASK_MANAGE` (tenant-wide) only, as recommended? | Gate C |
| **Q5** | Approve the module graph change **Timesheet → Approval** and the new codes: 8 × `APPROVAL.*` + `TIMESHEET.SUBMIT_ON_BEHALF`? | Gate B |
| Q6 | Pilot center and first month | Gate E |
