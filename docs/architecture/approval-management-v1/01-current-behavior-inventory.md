# 01 — Current behavior inventory (Gate A, read-only)

Status: **Gate A deliverable, awaiting approval.** Nothing in this folder changes code, schema, permissions or data.

Labels: **V** = VERIFIED, read in the source during Gate A. **A** = ASSUMED, inferred and not proven. **U** = UNKNOWN, could not be determined from the repositories.

Path roots:
- `Core:` = `Core.Platform/` (business API, .NET 8)
- `Auth:` = `Identity.Auth/auth-service/` (Spring Boot)
- `UI:` = `timesheet-management/` (Next.js 15 + antd 5)

Baseline worktree: Core.Platform has **uncommitted** changes in the Organization, Payroll **and Timesheet closing** handlers: the Phase 3A audit wiring (`TimesheetAuditLog`, `PayrollAuditLog`, `OrganizationAuditLog`, untracked) and messages moved to the `*Messages` classes. Gate A did not make these changes. Every statement here describes the working tree as of 2026-12-24, not HEAD. The UI has one modified file (`src/features/audit/components/AuditEntriesTab.tsx`). Auth is clean.

## 0. The three projects: responsibilities and dependencies (V)

| Project | Stack | Owns | Depends on |
|---|---|---|---|
| **Auth** (`Identity.Auth/auth-service`) | Spring Boot 4, JPA/Hibernate, Flyway, MySQL | users (`IsEnabled`/`IsLocked`/`IsDeleted`), tenants, roles (per tenant, data), permissions (global catalog), `UserRoles` (tenant-wide), `UserUnitRoles` (role in an org unit), `OrgUnits`/`OrgUnitTypes` (the "center" is a tenant-defined unit type), policy versions, permission audit (`PermissionAuditLogs`), tokens | Core's exported permission catalog (`Auth:src/main/resources/authz/core-platform-catalog.json`, synced at startup by `CatalogSynchronizer.sync`) |
| **Business / Core** (`Core.Platform`) | .NET 8 modular monolith, MediatR CQRS, EF Core + MySQL (database `timesheet`) | modules Classroom, Student, Timesheet, Payroll, Organization, WorkSchedule, Audit, Notification; business tables; per-module permission catalogs | Auth: tokens (identity only), the permission matrix (`/internal/authz/...`), the directory (`/internal/directory/tenants/{t}/...` through `Core:BuildingBlocks/Identity/IUserDirectory.cs` → `Core:Infrastructure/Identity/AuthServiceUserDirectory.cs`). It never reads auth tables. |
| **UI** (`timesheet-management`) | Next.js 15 App Router, React 19, TS strict, antd 5 only | screens, menu (`UI:src/layout/AppShell.tsx: NAV_ITEMS`), notification bell, page guides | Core API (`UI:src/shared/api/request.ts`), Auth API (`UI:src/shared/api/apiClient.ts: authApiClient`), permissions from `GET /api/authorization/me` (`UI:src/features/auth/context/AuthContext.tsx: hasPermission / hasPermissionInUnit`) |

Inside Core (V, `Core:docs/ai/development-guide.md`, enforced by `Core:Tests/TimeSheetManagement.Tests/Architecture/ModuleBoundaryTests.cs`):
- Modules reference each other only through `Modules.<X>.Contracts`, in this graph: Timesheet → Classroom, Payroll, Student, Organization, WorkSchedule; Payroll → Classroom; Audit → Organization.
- Every table has one owning module (`ModuleBoundaryTests.Owners`).
- `IUnitOfWork.CompleteAsync` is the single save (one transaction) and runs `ICommitCheck`s first.
- There is **no outbox and no broker**, on purpose (guide rule 7).

## 1. Timesheet month closing (first integration target)

### 1.1 Endpoints → permissions → state → side effects

Controller: `Core:Modules/Timesheet/Api/TimesheetClosingController.cs`, route `api/TimesheetClosing`. Permissions are in `Core:Modules/Timesheet/Authorization/TimesheetAuthorizationCatalog.cs`. **None of the closing permissions is `IsUnitScopable`, so they are tenant-wide only (V).**

| Endpoint | Permission (high-risk?) | Handler | State before → after (`TimesheetSubmissions.Status`) | Audit | Notifications | Proposed impact |
|---|---|---|---|---|---|---|
| `GET status?year&month` | `TIMESHEET.CLOSING_VIEW` | `GetMonthClosingStatusQueryHandler` → `TimesheetClosing.BuildStatusAsync` | read only; returns `MonthStatusDto(Year, Month, LockAt, IsLocked, IsAdmin, MyStatus, CanEdit, CanSubmit)` | – | – | Additive field possible later (approval progress). Existing fields unchanged. |
| `GET statuses?months=` | `CLOSING_VIEW` | `GetListMonthClosingStatusQueryHandler` | read only | – | – | unchanged |
| `GET submissions?year&month` | `SUBMISSION_VIEW` + `EnsureAsync(SubmissionView)` | `GetListTimesheetSubmissionQueryHandler` | read only. Rows = holders of `TIMESHEET.SUBMIT` (`GetByPermissionAsync(..., Submit, includeAdministrators:false)`) joined with submissions and payment status | – | – | unchanged |
| `PUT period` | `TIMESHEET.PERIOD_LOCK` (**HR**) | `SetTimesheetPeriodLockCommandHandler.Handle` | `TimesheetPeriods.LockAt` set or cleared (null) | `TimesheetAuditLog.PeriodLockAsync` (action `PeriodLockSet`, Before/After lock time) | `TIMESHEET_LOCKED` to holders of `SUBMIT` (no admins), only when `Notify && LockAt != null`; email on | unchanged (protected) |
| `POST submit {year,month}` | `TIMESHEET.SUBMIT` (not HR) | `SubmitTimesheetMonthCommandHandler.Handle` | none or `Reopened` → `Submitted`; sets `SubmittedAt`, clears `FinalizedAt`. **The subject is always the caller (`user.UserId`).** Refused unless `TimesheetLockRules.CanSubmit(closingDateSet, status)` | `TimesheetAuditLog.SubmissionAsync` (`MonthSubmitted`, Before/After status) | `TIMESHEET_SUBMITTED` to **every holder of `TIMESHEET.FINALIZE` tenant-wide, admins included**; carries year, month, teacherId; email on | Integration point (doc 06). Legacy behavior stays for tenants/months without approval. |
| `POST finalize {teacherId,year,month}` | `TIMESHEET.FINALIZE` (**HR**) + `EnsureAsync(Finalize)` | `FinalizeTimesheetMonthCommandHandler.Handle` | **any state, including no row** → `Finalized`; sets `FinalizedAt` and `ResolvedBy` (username). **It does not require `Submitted` (V).** | `SubmissionAsync` (`MonthFinalized`) | `TIMESHEET_FINALIZED` to the teacher (`TimesheetClosing.NotifyTeacherAsync`); `PAYROLL_READY` to holders of `PAYROLL.PAYMENT_APPROVE` (admins included); email on | The adapter's completion target (doc 03). Legacy endpoint is kept. |
| `POST reopen {teacherId,year,month}` | `TIMESHEET.REOPEN` (**HR**) + `EnsureAsync(Reopen)` | `ReopenTimesheetMonthCommandHandler.Handle` | any state → `Reopened`; clears `FinalizedAt`. **Refused if any `PayrollPayment` exists** (`IPayrollPaymentQueries.GetStatusAsync`; messages `ReopenBlockedApproved` / `ReopenBlockedPaid`) | `SubmissionAsync` (`MonthReopened`) | `TIMESHEET_REOPENED` to the teacher | Must cancel an active approval (doc 03). |

Rules and entities (V):
- `Core:Modules/Timesheet/Application/Services/TimesheetLockRules.cs`
  - `CanEdit(isPrivileged, periodLocked, status)` is true when the caller is privileged, or the month is `Reopened`, or it is unlocked and not `Submitted`/`Finalized`.
  - `CanSubmit(closingDateSet, status)` is `closingDateSet && (status == null || Reopened)`.
  - **Submitting is allowed before and after `LockAt`.** `LockAt` locks editing only; it is not a submission deadline.
- `Core:SharedKernel/Domain/Entities/TimeSheet/TimesheetSubmission.cs`: `TeacherId` (Guid, **a user id**), `Year`, `Month`, `Status`, `SubmittedAt`, `FinalizedAt`, `ResolvedBy`.
  - Unique index `(TeacherId, Year, Month)` (`Core:Infrastructure/Database/MySqlDBContext.cs` line 123). TenantId is not in it; the teacher id is globally unique.
  - **No concurrency token.**
- `Core:SharedKernel/Domain/Entities/TimeSheet/TimesheetPeriod.cs`: `LockAt` (UTC) and `IsLocked(now)`. Unique `(TenantId, Year, Month)`.
- `Core:SharedKernel/Enums/TimesheetSubmissionStatus.cs`: `Submitted=1`, `Finalized=2`, `Reopened=3`.
- `Core:Modules/Timesheet/Application/Services/TimesheetLockGuard.cs: EnsureCanChangeAsync`
  - Every session write is judged for the session **owner** (substitute, else the class teacher).
  - It applies unit scope (`writeScope`) and ownership (`VIEW_ALL` scope).
  - Closing is bypassed only with `TIMESHEET.LOCKED_EDIT`, which is unit-scopable.
  - **So a `LOCKED_EDIT` holder can still change a Submitted month.** This is why revision detection is needed (doc 03).
- `Core:Modules/Timesheet/Application/Services/TimesheetClosing.cs`
  - `FindSubmissionAsync` uses `GetAll()`, which is `AsNoTracking`. Updates go through `UpdateAsync`.
  - `NotifyTeacherAsync` returns `null` when the teacher is not a user of the tenant.
  - `AdminOnly` is the message used for permission refusals.

Month/year deep link (V):
- Closing notifications carry `Year`/`Month`/`TeacherId` and **no** `TargetRoute`.
- `UI:src/features/notification/components/NotificationBell.tsx: openNotification` pushes `/timesheets` and calls `requestOpenMonth(y, m)`; for types starting `KPI_` it pushes `/kpi`.
- That function lives in `UI:src/shared/events/openMonth.ts` and uses sessionStorage plus `OPEN_MONTH_EVENT`. It is consumed by `UI:src/features/timesheet/pages/TimesheetManagementPage.tsx`.
- **No `?year=&month=` query parameter is used.**

Tests (V): `Core:Tests/TimeSheetManagement.Tests/TimesheetClosingHandlerTests.cs` (8 tests), `TimesheetLockRulesTests.cs`, `TimesheetOwnershipTests.cs`, `SessionCompletionTests` (per the dev guide), `Authorization/HighRiskRollbackTests.cs` (skipped without MySQL).

### 1.2 Center/tenant scoping of a teacher-month (V)
- `TimesheetSubmissions` has **no `OrgUnitId`**. A teacher-month is a tenant-level record.
- A teacher's center can only be derived from the data:
  - from the classes taught that month (`ClassRooms.OrgUnitId`, via `IClassroomQueries.GetByIdsAsync` in `TimesheetLockGuard`), or
  - from Organization assignments (`Core:Modules/Organization/Contracts/IEmployeeAssignmentSource.cs: GetAssignmentsAsync`, `AssignmentSummary.OrgUnitId`).
- **A teacher may teach in several centers in one month (A, likely).** Nothing defines "the" center of a teacher-month. See conflict **K3**.

## 2. Payroll and KPI (protected: no change in V1)

Controllers: `Core:Modules/Payroll/Api/PayrollPaymentsController.cs` (`api/Payroll/Payments`) and `Core:Modules/Payroll/Api/KpiController.cs` (`api/TimeSheets/KPI`). Catalog: `Core:Modules/Payroll/Authorization/PayrollAuthorizationCatalog.cs`.

| Use case (handler) | Permission (HR, unit-scopable) | State | Guards | Audit (`PayrollAuditLog`) | Notification |
|---|---|---|---|---|---|
| `ApprovePayrollCommandHandler` | `PAYROLL.PAYMENT_APPROVE` (HR, tenant-wide) | no row → `PayrollPayments` Approved (`PayrollPaymentStatus.Approved=1`); amounts frozen | per teacher, refusals are skipped with a reason. **Ready = `PayrollPayments.IsReadyForApproval(status)` = `Submitted` OR `Finalized`** (`Core:Modules/Payroll/Application/Services/PayrollPayments.cs` line 27) | `PaymentApproved`, no unit | `PAYROLL_APPROVED` to `PAYMENT_MARK_PAID` holders |
| `RevokePayrollApprovalCommandHandler` | `PAYMENT_APPROVE` | Approved → row **hard-deleted** with its adjustments | refused if Paid | `PaymentRevoked` | none |
| `MarkPayrollPaidCommandHandler` | `PAYMENT_MARK_PAID` (HR, tenant-wide) | Approved → Paid (`=2`) | skips not-approved / already paid / negative net | `PaymentPaid` | `PAYROLL_PAID` to the teacher (includes net amount; email) |
| `UndoPayrollPaidCommandHandler` | `PAYMENT_MARK_PAID` | Paid → Approved | refused if not Paid | `PaymentPaidUndone` | none |
| `RequestKpiChangeCommandHandler` | `PAYROLL.KPI_MANAGE` (HR, unit-scopable, `IUnitScopedRequest`) | older Pending → Superseded; new Pending | `IClassUnitScope.EnsureInScopeAsync`, `KpiChangeRules.EnsureCanChangeAsync` | `KpiRequested`, class unit | `KPI_CHANGE_REQUESTED` to `KPI_APPROVE` holders **in the class unit**, minus the requester |
| `ApproveKpiChangeCommandHandler` | `PAYROLL.KPI_APPROVE` (HR, unit-scopable) | Pending → Approved; KPI applied | scope; **self-approval refused (`RequestedById == user.UserId` → `KpiCannotApproveOwn`, 403)**; rule re-check | `KpiApproved` | `KPI_CHANGE_APPROVED` to the requester |
| `RejectKpiChangeCommandHandler` | `KPI_APPROVE` | Pending → Rejected (note required) | scope; self refused (`KpiCannotHandleOwn`) | `KpiRejected` | `KPI_CHANGE_REJECTED` |

Facts relevant to approval (V):
- **Pay can already be approved for a `Submitted` (not finalized) month.** The doc comment on `IsReadyForApproval` says this is deliberate. It conflicts with the XML docs of `ApprovePayrollCommand` and the `PaymentApprove` description, which say "finalized". Whichever is meant, this is **the central conflict K1** with an approval chain placed between Submitted and Finalized.
- Concurrency:
  - `PayrollPayments` has a unique index `(TeacherId, Year, Month)`. The loser of a race gets a `DbUpdateException`, mapped to 400.
  - `KpiChangeRequests` has **no** unique pending constraint and no concurrency token. Two concurrent approvals can both pass (pre-existing, out of scope; recorded as risk R12).
- Confidentiality:
  - Payment, rate and tax permissions are not unit-scopable.
  - Unit-scoped timesheet viewers get `TimesheetResult.AmountsHidden = true` (`Core:Modules/Timesheet/Application/Queries/GetListTimesheet/GetListTimesheetQueryHandler.cs: HideAmounts`).
  - Payment audit lines carry no unit, so only tenant-wide `AUDIT.VIEW` holders see them.
- Payroll reads closing state through the port `Core:Modules/Payroll/Contracts/IPayrollTimesheetSource.cs` (`GetClosingStatusesAsync`, `GetLockedMonthsAsync`, `GetSessionsAsync`). Timesheet implements it in `Core:Modules/Timesheet/Application/Services/PayrollTimesheetSource.cs`.
- KPI locking treats only `Finalized` as closed (`KpiChangeRules.GetMonthInfoAsync`).
- Tests: `Core:Tests/TimeSheetManagement.Tests/Payroll/PayrollPaymentTests.cs` (19), `KpiChangeRequestTests.cs` (16, including `NobodyApprovesTheirOwnRequest`).

## 3. Audit, notifications, messages (V)

**Audit**
- `Core:BuildingBlocks/Audit/IAuditTrail.cs: RecordAsync(AuditRecord)` only stages the line; it is saved with the change.
- `AuditRecord(Module, EntityType, EntityKey, Action, Summary, OrgUnitId?, SubjectEmployeeId?, Before?, After?, Reason?, Notice?, AlsoNotifyEmployeeIds?)`.
- The actor (`ActorUserId`, `ActorName`) is stamped by `Core:Modules/Audit/Application/Services/AuditTrail.cs`.
- Entity: `Core:SharedKernel/Domain/Entities/Audit/AuditEntry.cs`.
- **Append-only by convention only.** The generic repository exposes Update/Delete; no code calls them on audit lines, and no trigger guards them (risk R9).
- Visibility: `AUDIT.VIEW` is unit-scopable; a line with no unit is visible only tenant-wide (`GetAuditEntriesQueryHandler`).

**Notices from audit**
- `Core:Modules/Audit/Application/Services/AuditNoticeFlush.cs` is an `ICommitCheck`.
- It tells employees **with a login**, never the actor, once per request, **in the app only** (`SendEmail:false`).

**Notifications**
- `Core:BuildingBlocks/Notifications/INotificationService.cs: NotifyAsync(recipients, NotificationMessage)`.
- `NotificationMessage(Type, Title, Message, Year?, Month?, TeacherId?, AnnouncementId?, SendEmail=true, IsHtml=false, TargetRoute?, TargetQuery?)`.
- Entity: `Core:SharedKernel/Domain/Entities/TimeSheet/AppNotification.cs`.
- **No dedupe key and no unique constraint.** The only dedupe is by recipient within one call (`Core:Modules/Notification/Application/Services/NotificationService.cs`).
- Email goes through `IUnitOfWork.AfterCommit` (fire-and-forget; skipped if the save fails).
- **Type codes are string literals spread across the handlers.** Existing codes, all protected and not to be renamed:
  - `TIMESHEET_SUBMITTED`, `TIMESHEET_FINALIZED`, `TIMESHEET_REOPENED`, `TIMESHEET_LOCKED`, `PAYROLL_READY`
  - `PAYROLL_APPROVED`, `PAYROLL_PAID`
  - `KPI_CHANGE_REQUESTED`, `KPI_CHANGE_APPROVED`, `KPI_CHANGE_REJECTED`
  - `ANNOUNCEMENT`, `ASSIGNMENT_CHANGED`, `WORK_SCHEDULE_CHANGED`

**Frontend allow-list**
- `UI:src/features/notification/model/notificationTarget.ts: NOTIFICATION_TARGET_ROUTES = ['/work-schedule','/employees','/timesheets','/kpi','/salary','/payroll-report','/audit']`.
- Routes must match exactly. Queries must match `SAFE_QUERY`.

**Messages**
- `Core:Modules/<M>/Application/Messages/<M>Messages.cs` (e.g. `TimesheetMessages`).
- UI: `UI:src/features/<x>/model/messages.ts`.
- Auth: `*Messages.java` next to the feature.
- No i18n library; the texts are Vietnamese.

## 4. Roles, people, accounts (V unless marked)

- **Roles are per-tenant data with GUID ids.** There are no `MANAGER`/`ACCOUNTANT`/`DIRECTOR` codes anywhere (the auth discovery pass found only a commented-out `ROLE_MANAGER` in `Auth:src/main/java/com/identity/auth/application/usecase/AuthorizationExampleService.java`). The only reserved codes are `ADMIN` (system, tenant-wide only) and `SYSTEM_ADMIN` (platform). **The actual role ids and the role ↔ person mapping for "Manager / Accountant Manager / Accountant Leader / Director" are UNKNOWN**: they are tenant data in a database we may not read row-wise.
- Unit-scoped roles:
  - `Auth:...entity/UserUnitRoleEntity` is `(UserId, RoleId, OrgUnitId)`.
  - The context grants only `IsUnitScopable` codes, in that unit and its descendants (`Auth:...authz/AuthorizationContextService.java: contextFor`, private `unitPermissions`).
  - ADMIN cannot be held in a unit.
- "Who holds permission X (in unit U)": `AuthorizationContextService.holdersOf(tenant, permission, includeAdministrators, orgUnitId?)`.
  - Holders must also hold `MODULE.ACCESS`.
  - Only enabled, unlocked, non-deleted users of an active tenant count.
  - A unit role counts if held in U **or an ancestor** of U.
  - Exposed as `GET /internal/directory/tenants/{t}/users?permission=&orgUnitId=&includeAdministrators=`, and in Core as `IUserDirectory.GetByPermissionAsync(tenant, permission, includeAdministrators, orgUnitId)`.
- Gaps (V):
  - `GET /users?roles=` (`IUserDirectory.GetByRolesAsync`) counts **tenant-wide `UserRoles` only** (unit roles ignored) and does **not** exclude locked users.
  - **There is no "holders of role R in unit U" endpoint.**
  - **There is no user-active flag in `DirectoryEntry`**, and `GET /users/{id}` also returns disabled users.
  - Inactive users are refused at action time anyway: `contextFor` returns `userActive=false`, and Core answers 401.
- Employees without accounts:
  - `Core:SharedKernel/Domain/Entities/Organization/Employee.cs` has `Guid? UserId` (unique per tenant when set) and `EmployeeStatus` (`Active=1`, `Inactive=2`).
  - `EmployeeSummary.IsActive = BaseEntity.IsActive && Status == Active` (`Core:Modules/Organization/Application/Services/EmployeeAssignmentSource.cs`).
  - **Teachers in Timesheet are user ids** (`ClassRoom.TeacherId`, `TimesheetSubmission.TeacherId`), so a person without a login cannot own a timesheet month today. See conflict **K4**.
- Manager relationship: **none exists.** No field relates an employee to "their manager". The only hierarchy is the org-unit tree (`DirectoryOrgUnit.ParentId`). See conflict **K5**.
- Proxy, substitute, delegation:
  - The only "substitute" concepts are a *substitute teacher* of a session (`SubstituteTeacherId`) and `WorkScheduleEntry.SubstitutedFromEmployeeId`. Neither is a proxy action.
  - `PermissionDefinition.IsDelegable` exists but is unused.
  - **There is no submit-on-behalf today.**

## 5. Locking, idempotency, transactions, concurrency, migrations (V)

- One transaction per handler (`IUnitOfWork.CompleteAsync`). Commit checks run first: `HighRiskCommitCheck` re-checks high-risk permissions right before the save, and `AuditNoticeFlush` sends the audit notices.
- Optimistic concurrency exists only on `WorkScheduleRule.Version` (`.IsConcurrencyToken()`). `ErrorHandlingMiddleware` maps `DbUpdateConcurrencyException` and `DuplicateNameException` to **409**.
- Idempotency is per use case: skip-if-done in Payroll, and unique indexes. There is no idempotency-key mechanism.
- Tenant isolation (`Core:Infrastructure/Database/TenantIsolation.cs`): global filter, stamping, and cross-tenant FK refusal.
- Migrations: the latest is `20261223100833_AddAudit`. Each migration gets a deploy script `database/deploy/<id>_<Name>.sql` (idempotent) and an update to `Tests/.../Schema/live-schema.reference.txt`.
- **There is no feature-flag mechanism and no tenant-settings table.** Configuration lives in `appsettings` sections only.

## 6. Frontend (V)

- Layout: `UI:src/layout/AppShell.tsx`.
  - Theme tokens: `UI:src/app/providers.tsx` (`colorPrimary #4f46e5`, radius 10).
  - Feedback through `@/shared/feedback`.
  - Tables through `AppTable`.
  - Hero and guide: `PageHero guide=` with `UI:src/shared/guides/pageGuides.ts` (a guide is required for every new page).
- Route guard: the menu item is found by `pathname.startsWith(item.key)` (`AppShell.tsx` line 219), so a detail route inherits its parent's permissions.
- Not present in the repo:
  - `Form.List`, `Steps`, `Drawer`, `Transfer`
  - **drag-and-drop packages** (use move up/down)
  - dynamic `[id]` routes
  - a 503 handler
- Closing UI: `UI:src/features/timesheet/api/closingApi.ts`, `components/MonthClosingBanner.tsx` (teacher), `components/MonthClosingAdminModal.tsx` (admin).
- Pattern to reuse: approve/reject with a required reason, and self-request disabled, in `UI:src/features/kpi/components/KpiChangeRequestsPanel.tsx`.
- Pickers:
  - teachers: `useTeacherOptions` from `@/features/teacher`
  - org units: `OrgUnitTreeSelect` / `useOrgUnitOptions` from `@/features/organization`
  - roles: `tenantAdminApi.listRoles` (not exported)
- Cache: `UI:src/shared/api/http.ts: NEVER_CACHE` must include new workflow endpoints.

## 7. Baseline test results (executed 2026-12-24 on this machine)

| Project | Command | Result |
|---|---|---|
| Core build | `dotnet build Core.Platform.sln` | **0 errors**, 6 warnings (nullable CS8600 in `UpdateTimeSheetScheduleCommandHandler`, a duplicate using in `SaveAssignmentTests`) |
| Core tests | `dotnet test Tests/TimeSheetManagement.Tests --no-build` | **342 total: 338 passed, 0 failed, 4 skipped.** Skipped: `SchemaReconciliationTests` ×3 and `HighRiskRollbackTests` ×1 (need MySQL/Docker) |
| Auth | `mvnw -o test` (in `auth-service`) | **196 total: 0 failures, 0 errors, 12 skipped** (`FlywayBaselineMySqlTest`, MySQL) |
| UI typecheck | `npx tsc --noEmit -p .` | exit 0 |
| UI lint | `npm run lint` | exit 0, 1 warning (`<img>` in `ItsAcademyTemplate.tsx`) |
| UI tests | `npm test` (vitest) | **19 files, 105 tests passed** |

`npm run build` was not run: the guide forbids it while the dev server may be running. MySQL-backed tests are **unverified** in this environment.

## 8. Protected files and behaviors (must not change without a separately approved gate)

- **Payroll module, all of it:**
  - `Modules/Payroll/**`, including `PayrollPayments.IsReadyForApproval`, `KpiChangeRules`, and all 7 handlers listed above
  - their notification codes and audit lines
- **Timesheet closing:**
  - endpoint contracts and payloads of `TimesheetClosingController`
  - `TimesheetLockRules`, `TimesheetLockGuard`
  - the notification codes and recipients of the four closing handlers for tenants or months **not** under approval
  - `MonthStatusDto` existing fields
- Notification contracts: every existing type code, `NotificationMessage`, `AppNotification`; the bell's month deep link (`openMonth.ts`).
- Authorization: existing permission codes, `IsHighRisk`/`IsUnitScopable` flags, `holdersOf` semantics, and the catalog JSON (regenerated only by `CatalogExportTests`).
- Data: no change to existing rows. No retroactive instances.
