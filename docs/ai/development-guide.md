# Development guide (for AI agents)

English, rule-oriented counterpart of the Vietnamese docs in `docs/` (`getting-started.md`, `architecture.md`, `feature-development.md`, `coding-conventions.md`, `database.md`). Both must say the same thing: when you change a rule or the structure, update both in the same change.

## What this is

Core.Platform is the business API: a **modular monolith** on .NET 8, ASP.NET Core, MediatR (CQRS), EF Core + MySQL (database `timesheet`, shared with the Java auth service). Users, roles and permissions belong to the auth service, not here. Design goal: a module (Payroll first) can later run as its own service without rewriting business code.

## Layout

```text
Core.Platform/     host: Program.cs, middleware, MediatR + module wiring; no business controllers
BuildingBlocks/    CQRS runners, pipeline behaviors (UserContext, Validation), authorization, PagedResult, Helpers
SharedKernel/      entities, enums, repository contracts (not split per module yet)
Domain/            IUnitOfWork contract
Infrastructure/    MySqlDBContext, repositories, UnitOfWork, Migrations, AddInfrastructure(); references NO module
Modules/<Module>/  Api/ Application/{Commands/<UseCase>/, Queries/<UseCase>/, Validators/, Services/, EventHandlers/, Helpers/, Messages/}
                   Authorization/<Module>AuthorizationCatalog.cs  Contracts/  Infrastructure/<Module>Module.cs
Tests/TimeSheetManagement.Tests   xUnit: Architecture/, Authorization/, Schema/, Payroll/, handler tests
database/          SQL by purpose: deploy/ (idempotent migration scripts), maintenance/, setup/, reports/, authorization/
docs/              Vietnamese docs; docs/reference/ (English records); docs/authorization/ (catalog JSON, role mapping, ownership register)
```

Modules: Classroom, Student, Timesheet (timesheets, weekly schedules, month closing), Payroll (salary rates, KPI, tax, payroll approval/payment, revenue, pay calculation), Organization (job positions, employees with or without a login, assignments of an employee to an organization unit; the teacher picker `GET api/Organization/Teachers`), WorkSchedule (shifts, weekly rules and per-day exceptions of staff work schedules, overlap warnings), Approval (multi-level approval engine shared by modules: definitions, versions, tasks; `APPROVAL.*`), Audit (the change log of every module and the notices to the employees a change concerns), Notification (announcements, inbox; `INotificationService`).

## Module boundaries (hard rules, checked by `Architecture/ModuleBoundaryTests`)

1. A module uses only its own tables (ownership table: `docs/reference/module-boundaries.md`). New tables must be assigned to a module in the test.
2. A module references another module only through `Modules.<Other>.Contracts`, never its `Application`.
3. Project references, no cycles: Timesheet → Classroom; Timesheet → Payroll → Classroom; Timesheet → Student → Classroom; Timesheet → Organization; Timesheet → WorkSchedule → Organization; Audit → Organization; Classroom, Organization, Notification and Approval reference no module (a module that owns an approval process references `Modules.Approval.Contracts` and implements `IApprovalProcess` + `IApprovalBusinessAdapter`; Timesheet does so in Gate C).
4. Data needed against the reference direction: the consumer declares a port in its own `Contracts` (e.g. `IPayrollTimesheetSource` in Payroll.Contracts); the owner implements it in `Application/Services/` and registers it in `Add<Module>Module()`.
5. A change that must propagate: publish a MediatR event from `Contracts` (e.g. `ClassroomDeleted`, `ClassroomLevelChanged`, `ClassroomTeacherChanged`); the other module handles it in `Application/EventHandlers/`, staging only, saved in the same `CompleteAsync`.
6. Users/roles: only via `IUserDirectory`, implemented by `AuthServiceUserDirectory`, which calls the auth service's internal directory API (`/internal/directory/tenants/{tenantId}/...`, scope `directory.read`, its own service token separate from the authorization scopes). Core never reads the auth tables (no SQL on `users`, `roles`, `userroles`, `rolepermissions`, `permissions`, `tenants`). Every call takes a tenant. Failures throw `UserDirectoryUnavailableException` (503), never an empty list. "Who holds a permission" is the auth service's `AuthorizationContextService.holdersOf`, the same rule as `contextFor`.
7. Not now, on purpose: per-module DbContext/schema/migrations, outbox, message broker.

## Request flow and Unit of Work

- Controller → `ICommandRunner` / `IQueryRunner` → pipeline (user context, FluentValidation) → handler.
- Controllers never use `IUnitOfWork` or services; they only map HTTP to a command/query.
- Repositories only stage. `IUnitOfWork.CompleteAsync()` is the single save (one SaveChanges = one transaction), called exactly once per handler, after every change including notifications. It runs commit checks (high-risk re-check) first. Work that must wait for the save (email) goes through `IUnitOfWork.AfterCommit`.
- Queries never save and return DTO/Result types, not entities.
- `Repository.GetAll()` is read only (`AsNoTracking`): a change to an entity loaded with it is silently NOT saved. To change an existing row load it with `GetByIdAsync` or `GetListByCondition(...)` (tracked), or call `UpdateAsync`. A handler test on the in-memory doubles cannot see this; test a change on the real unit of work over EF in memory (`Organization/SaveAssignmentTests`).
- Services exist only for what other modules call (`INotificationService`, `ITaxService`, `IMonthlyPayrollCalculator`); use-case logic lives in its handler.
- MediatR is registered once in the host (`Core.Platform/ServiceCollection.cs`); modules register only their own catalog/validators/services in `Add<Module>Module()`.

## Errors

| Check | Where | Result |
|---|---|---|
| Plain input (required, length, range, format) | FluentValidation validator in `Application/Validators/` (one per command/query) | 400 |
| Needs the database | handler: `throw new ArgumentException(msg)` | 400 |
| Not found | handler: `throw new KeyNotFoundException(msg)` | 404 |
| Duplicate | handler: `throw new DuplicateNameException(msg)` | 409 |

Never signal errors with magic values (`null`/`false`/`-1`/`Guid.Empty`); some legacy handlers still do — fix when touched. Exception messages are user-facing Vietnamese. `ErrorHandlingMiddleware` maps exceptions; never leak internals.

## Authorization

- Tokens prove identity only (user id + tenant). Permissions come from the auth service's versioned permission matrix (version re-confirmed at most every 5 s). No modes, no legacy role rules.
- Each module declares codes in `Authorization/<Module>AuthorizationCatalog.cs` as `MODULE.ACTION` built from `ModuleCode + Separator + "ACTION"`, each with `[Permission("description")]`. Every module has `MODULE.ACCESS`; an action works only together with its module's ACCESS.
- Every endpoint has `[HasPermission(<Catalog>.<Code>)]`. `[AuthenticatedEndpoint]` only for own-data endpoints, and each must be listed in `PhaseTwoEnforcementTests.OnlyTheApprovedEndpointsNeedNoPermission`.
- High-risk operations (money, salary rates, KPI, month lock/finalize/reopen, admin): `[Permission("...", IsHighRisk = true)]`; they are checked again right before save (`HighRiskCommitCheck`) → 403 and nothing saved if revoked.
- After adding/changing codes: `UPDATE_AUTHZ_CATALOG=1 dotnet test --filter CatalogExportTests` rewrites `docs/authorization/catalog/core-platform-catalog.json` (never edit by hand) and the auth-service copy; commit both. Roles get permissions on the admin "Ma trận phân quyền" screen (ADMIN holds all).
- Never trust `TenantId`/`UserId` from the request body; take them from the user context.
- Tenant isolation (Phase 4, D16). Every `BaseEntity` has `TenantId`. `MySqlDBContext` (`TenantIsolation`) filters every query by the signed-in user's tenant (`ITenantContext`, set by `TenantMiddleware` from the token's `tenant_id`; no tenant → nothing visible), stamps new rows, and on save refuses a row of another tenant, a row moved to another tenant, and a foreign key pointing at another tenant's row (`OperationNotAllowedException`, 403). Never set `TenantId` in handlers, never use `IgnoreQueryFilters`, and look rows up through the filtered queries (`Repository.GetByIdAsync` does not use `FindAsync`). Uniqueness is per tenant (class code, closing month, tax code). The catalogs (salary rates, KPI criteria and scale, tax contract types and rules) are per tenant and set up by the tenant; nothing is seeded by code (optional starting values: `database/setup/tenant_default_catalogs.sql`). A reference to a *user* (a teacher id from the request) is not a database foreign key: a command that names users implements `IReferencesUsers`, and `UserReferenceBehavior` refuses ids that are not users of the caller's tenant (via the tenant-limited `IUserDirectory`) before the handler runs; do the same for any new command that takes a teacher id. Tests: `TenantIsolationTests`, `UserReferenceBehaviorTests`.
- Existing data: the AddTenantIsolation migration adds `TenantId` empty (a row with no tenant is invisible to everyone); `database/maintenance/assign_existing_data_to_tenant.sql` gives it to the tenant that owns it. Until that is done on a database, `Security:InterimAllowedTenantIds` (`TenantAccessRequirement`, on every policy) lists the tenants allowed on the business API; others get 403. It is required in every environment, Development included (empty → the API refuses to start; tests: `PhaseSSecurityTests`).
- Per-person data needs an ownership check on writes, not only the module permission. Timesheets: a session belongs to who taught it (substitute, else the class teacher); without `TIMESHEET.VIEW_ALL` only own sessions can be created/changed/deleted (`OperationNotAllowedException`, 403); month closing is judged for the session's **owner** (locked, or owner submitted/finalized) unless `TIMESHEET.LOCKED_EDIT`. Every timesheet write goes through `TimesheetLockGuard.EnsureCanChangeAsync` (tests: `TimesheetOwnershipTests`).
- Only sessions confirmed as taught ("đã dạy xong", `TimeSheets.CompletedAt`) are paid: `PayrollTimesheetSource` and the timesheet list's monthly totals leave unconfirmed ones out. Confirmation is allowed from the session's (Vietnam) day on and until the month is closed for the owner (tests: `SessionCompletionTests`).
- A class's monthly KPI is never set directly: `PAYROLL.KPI_MANAGE` requests a change (`KpiChangeRequests`; its required "lý do đạt KPI" note is also the reason), someone else with `PAYROLL.KPI_APPROVE` approves (applied to `TeacherClassMonthlyKPIs`) or rejects with a note. Refused once the month is closed for the class: locked, or its own teacher or anyone who taught it that month (substitutes included) is Finalized or has approved pay (`KpiChangeRules`; `GET api/TimeSheets/KPI/Month` gives the screen these locks and who taught each class; tests: `KpiChangeRequestTests`).
- Payroll adjustments (`PayrollAdjustments`, owned by a `PayrollPayment`): bonuses/penalties added when approving (`PAYROLL.PAYMENT_APPROVE`), corrections when marking paid (`PAYROLL.PAYMENT_MARK_PAID`). Each has a positive amount (the kind gives the sign: Bonus/AddBack add, Penalty/Deduction subtract), a required reason, and a target: Gross (tax recomputed with the teacher's plan of that month) or Net (after tax). `PayrollPayment` keeps BaseGross/BaseTax (timesheet pay at approval, used for the "live figure differs" check), Gross/Tax/Net (approved, with the approval's adjustments) and PaidGross/PaidTax/PaidNet (paid). Never edited: withdrawing the approval removes all of them, undoing "paid" removes the payment-stage ones. A negative net is refused. Teachers see them on the timesheet month card (`TimesheetResult.Payments` via `IPayrollPaymentQueries.GetSummariesAsync`) and in the "paid" notification. The revenue report counts them as a month cost "không gắn lớp" (tests: `PayrollPaymentTests`).
- Responses: missing permission 403; inactive user/tenant 401; auth service unreachable 503.

## Dates, money, helpers

- Stored timestamps are UTC: `DateTime.UtcNow`, never `DateTime.Now`. Mark values read from MySQL with `UtcDates.AsUtc()`.
- Business "today"/"this month": `VietnamTime` (never the server clock). Months: `CalendarMonth`. Money: `decimal`, formatted with `MoneyFormat.Vnd`. All in `BuildingBlocks/Helpers` — reuse, don't rewrite.

## Conventions

- One type per file, file named like the type; namespaces match folders (`Modules.<Module>.Application.Commands.<UseCase>`).
- Names: `<Verb><Noun>Command` + `...CommandHandler`; `Get<...>Query` + `...QueryResult`; `<Request>Validator`; events in past tense in `Contracts`; ports `I<Noun>Queries`/`I<...>Source`; controllers plural (`ClassroomsController`); private fields `_camelCase`; `Async` suffix.
- Nullable is enabled: handle null explicitly, no `!` to silence warnings. Prefer `sealed` for new classes. Pass `CancellationToken`. No `async void`, `.Result`, `.Wait()`. Use `IOptions<T>` for configuration.
- Identifiers and comments in English; comments explain why. `/// <summary>` on non-obvious public members. No commented-out code.
- Lists are paged (`PagedResult<T>`); avoid N+1; index columns that are filtered/joined.
- Public routes keep the legacy `api/TimeSheets/...` prefix for existing endpoints; new areas may use their own prefix (`api/Payroll/...`).
- User HTML (announcements) is sanitized (see `AnnouncementHtmlTests`).

## No hard-coded business data (all three repos: Core, auth service, frontend)

- Business lists and settings (centers, job positions, categories, modes, rates, KPI criteria and scale, tax contract types, ...) are data: stored in the database per tenant, managed on screens, read through the API. Never seed them from application code, and never write logic that depends on one of their codes or names (use a flag or field the tenant sets, e.g. `Position.IsTeaching`, or let the user choose).
- Hard-code only what services must agree on to work together: permission and module codes of the catalog (checked by endpoints, synced to the auth service's database), API routes and field names, OAuth scopes and token claim names, and enum values that are part of an API contract or of a workflow's state machine (statuses such as Submitted/Finalized).
- Optional starting data is an idempotent SQL script in `database/setup/` (e.g. `tenant_default_catalogs.sql`) that an operator may run for one tenant; the application works without it. Nothing is created automatically when a tenant starts using the API.
- Existing hard-coded values found in the code (e.g. the KPI factors in `CalculationSalaryService.CalculateKi`, the 2% `TaxPlan.Fallback`) are moved to data in the phase that touches them, after the user decides how; do not change pay behaviour silently.

## Texts and messages (all three repos)

- User-facing texts (exception messages, validation messages, notification titles and bodies, labels sent to the UI) are never written inline in business classes (handlers, services, validators, behaviors, entities). They live as constants in a messages class: `Modules/<Module>/Application/Messages/<Module>Messages.cs` per module, `BuildingBlocks/Messages/SharedMessages.cs` for the shared pipeline. Texts with values use placeholders (`string.Format` / interpolation of the constant's parts), never string concatenation in the business code.
- Technical log templates (English, for developers) may stay where they are logged.
- New and changed code follows this; existing inline texts are moved when their class is touched.

## Database

- EF owns business tables; the auth service (Flyway) owns `users`, `roles`, `userroles`, `permissions`, `rolepermissions`, `tenants`, `refreshtokens`, `passwordresettokens`, `ServiceClients`. Never touch the other side's tables.
- New migration: `dotnet ef migrations add <Name> --project Infrastructure --startup-project Core.Platform`; review it; never edit an applied migration; generate the idempotent deploy script into `database/deploy/<id>_<Name>.sql` (`dotnet ef migrations script <Prev> <Name> --idempotent ...`); update `Tests/TimeSheetManagement.Tests/Schema/live-schema.reference.txt` (structure only) so `SchemaReconciliationTests` passes; check `dotnet ef migrations has-pending-model-changes`.
- New SQL scripts go in `database/<purpose>/` with a header comment (what, why, where, re-runnable?, how to verify); data fixes run in a transaction with before/after SELECTs.
- **Never commit real data** (dumps, exports), passwords or secrets (hashes only). Inspect only the structure of real databases (`information_schema`); give row-level queries to the user to run on a copy.
- Known schema gaps (model vs live, collation mismatch blocking Phase 4 FKs): `docs/reference/schema-reconciliation.md`.

## Validation

```bash
dotnet build Core.Platform.sln
dotnet test Tests/TimeSheetManagement.Tests   # MySQL tests need TEST_MYSQL_CONNECTION or Docker, else skipped
```

Architecture and authorization tests must pass. Money/pay/tax/KPI/month-lock logic needs tests for normal and edge cases.

## Change checklist

- [ ] Use case in `Commands/<UseCase>/` or `Queries/<UseCase>/`, one type per file; validator in `Validators/`.
- [ ] Controller only sends commands/queries; `[HasPermission]` (or approved `[AuthenticatedEndpoint]`).
- [ ] One `CompleteAsync()` per handler; errors as exceptions.
- [ ] No other module's tables; only other modules' `Contracts`.
- [ ] UTC timestamps; `VietnamTime` business dates; `decimal` money.
- [ ] New permissions in the catalog, JSON exported, `IsHighRisk` where needed.
- [ ] Schema change → migration + deploy script + schema reference updated.
- [ ] build + tests pass; Vietnamese docs and this guide updated if rules/structure changed; unrelated worktree changes preserved.

## Organization units and scope (HR extension, Phase 1; plan `docs/plans/01-center-rbac-plan.md`, D1-14)

- The tenant's units form a tree (`OrgUnits` with `ParentId`, typed by `OrgUnitTypes`) owned by the **auth service**; Core knows them through `IUserDirectory.GetOrgUnitsAsync`. Unit types and units are data the tenant manages, never seeded.
- A role can be held tenant-wide or in one unit; in a unit it grants only permissions flagged `IsUnitScopable = true` in the catalog, there and in all active descendant units, never mixed across units. The auth service expands the tree; Core receives `unitPermissions` (unit id → codes).
- Data owned by a unit: `ClassRooms.OrgUnitId`, `Students.OrgUnitId`, `EmployeeAssignments.OrgUnitId`. A command that names a unit implements `IReferencesOrgUnits`; `OrgUnitReferenceBehavior` accepts only an active unit of the caller's tenant whose type has `CanOwnData`.
- A request on unit-scopable data implements `IUnitScopedRequest` (`ScopePermission`, `Scope`). `UnitScopeBehavior` sets `Scope` from the matrix and refuses (403) a request that is not unit-scoped when the caller reached the endpoint only through a unit role (fail closed). Handlers keep only rows of `Scope` when reading; writes outside it are 403 (`IClassUnitScope.EnsureInScopeAsync`, shared by every module in `Modules.Classroom.Contracts`), reads of a single row outside it are 404.
- Permissions not marked unit-scopable (rates, tax, payment, EMPLOYEE_MANAGE, POSITION_MANAGE) are tenant-wide only. Unit-scoped viewers of timesheets see amounts hidden (`TimesheetResult.AmountsHidden`).
- One person cannot hold the same position with overlapping dates in a unit, in any unit above it, or in any unit below it (`SaveAssignmentCommandHandler`, branch from `OrgUnitBranch`; 409). The same position in a different branch, a different position, or non-overlapping dates is allowed.
- Existing data is attached to units with `database/maintenance/assign_classrooms_to_org_units.sql`. User-facing texts of every module are in `Modules/<M>/Application/Messages/<M>Messages.cs`.

## Work schedule (HR extension, Phase 2; plan `docs/plans/02-work-schedule-plan.md`)

- Module `WorkSchedule`, permissions `WORK_SCHEDULE.*` (all unit-scopable except `MY_VIEW`; `EDIT_PAST` is checked in `WorkChangeGuard`, not at an endpoint). Staff, positions and assignments come only through `Modules.Organization.Contracts.IEmployeeAssignmentSource`; teaching sessions through `ITeachingScheduleSource` (declared here, implemented by Timesheet).
- A weekly rule (`WorkScheduleRules`) is stored once and expanded on read (`WorkScheduleCalculator`, at most 93 days per read, no background job). Only exceptions and one-off shifts are rows of `WorkScheduleEntries`. A session's `SourceKey` is stable: `WS:rule:{ruleId}:{yyyy-MM-dd}` or `WS:manual:{entryId}`; Phase 3 attendance refers to it.
- A rule copies the shift's name and hours (snapshot), so editing a shift never changes past sessions; changing a rule from a date ends the old rule the day before and starts a new one. `WorkScheduleRules.Version` is an optimistic concurrency token (`DbUpdateConcurrencyException` → 409).
- One person cannot have overlapping sessions (409 `WorkOverlapGuard`); overlap with a teaching session is only a warning that a user with `CONFLICT_REVIEW` can mark reviewed. Changing a day before today needs `EDIT_PAST` for the unit and a reason; a session locked by `IWorkAttendanceLock` (Phase 3; now never locked) cannot change (409). Every change is recorded through `IWorkScheduleLog`, which words it in Vietnamese and passes it to `IAuditTrail` (see Audit below); the module has no log table of its own. Tests: `WorkSchedule/WorkScheduleCalculatorTests`, `WorkSchedule/WorkScheduleHandlerTests`.

## Audit and notices (plan `docs/plans/03-audit-notification-plan.md`)

- One change log for all modules: module `Audit`, table `AuditEntries`, permissions `AUDIT.ACCESS` and `AUDIT.VIEW` (unit-scopable: a line belongs to the unit the change was made in; a line of no unit is only for a tenant-wide holder). Read only: `GET api/Audit/Entries` and `GET api/Audit/Modules`. No module keeps a log table of its own; a new module records its changes the same way.
- A module records a change with `BuildingBlocks.Audit.IAuditTrail.RecordAsync(AuditRecord)`. It only stages the line in the request's unit of work, so the line is saved with the change in the single `CompleteAsync`. The module words `Summary` (from its Messages class), `Before` and `After` itself; Audit never learns business meaning. Texts are cut (2000 characters; summary and reason 500).
- Tell the employee: give `AuditRecord.SubjectEmployeeId` and a `Notice` (type, title, message, `TargetRoute`, `TargetQuery`; `AlsoNotifyEmployeeIds` for a second person). Right before the save, `AuditNoticeFlush` (an `ICommitCheck`) tells each employee who has a login, in the app only (no email), once per request however many changes concern them, and never the person who made the change. It resolves its services lazily because the unit of work itself receives the commit checks.
- A notification stores `TargetRoute`/`TargetQuery`. The frontend opens only the pages of its own allow-list (`notificationTarget.ts`) with a plain query, so a page that notices should point to must be added there. Mail stays for important events (pay, month closing) and is decided by those handlers.
- Wired so far: WorkSchedule (`WorkScheduleLog`) and Organization (`OrganizationAuditLog`: positions, employees, assignments, teacher import; an assignment change tells the employee, target `/employees`). Timesheet month closing (`TimesheetAuditLog`: submit, finalize, reopen, closing date) and Payroll pay and KPI (`PayrollAuditLog`: approve, paid, revoke, undo paid, KPI request/approve/reject) are wired too; their lines carry no notice because those handlers already notify, and pay lines carry no unit (tenant-wide viewers only). Not yet wired: timesheet sessions and schedules, pay rates, KPI criteria and scale, tax setup, revenue entries.
- The permission history of the auth service (roles, permissions, members) stays in the auth service; the frontend shows it in a second tab of the same `/audit` screen.
- Tests: `Audit/AuditTrailTests`, `Audit/AuditQueryTests`, `WorkSchedule/WorkScheduleHandlerTests`.

## Approval (plan `docs/architecture/approval-management-v1/`, doc 10 is authoritative)

- Module `Approval`, tables `ApprovalProcessSettings`, `ApprovalDefinitions`, `ApprovalDefinitionVersions`, `ApprovalLevels`, `ApprovalInstances`, `ApprovalInstanceUnits`, `ApprovalTasks`, `ApprovalTaskCandidates`, `ApprovalActions` (append only). Permissions `APPROVAL.*`; high-risk: DEFINITION_PUBLISH, PROCESS_ENABLE, TASK_ACT, TASK_MANAGE.
- Off by default: a process exists only when a module registers `IApprovalProcess` + `IApprovalBusinessAdapter`; each process has mode Off/Shadow/Enforce per tenant or unit (`ApprovalProcessSettings`). Business modules use `IApprovalRequests` (Contracts) and never touch approval tables.
- Adapter methods only stage; the engine never calls `CompleteAsync` (one per handler). A published version is immutable; instances keep their version and snapshot revision. Stale tokens (`Version`) are 409.
- Approvers: specific users, scoped roles (`IUserDirectory.GetByRolesInUnitAsync`, fail closed) or `NEAREST_UNIT_HOLDERS`; ADMIN is never assigned automatically; the submitter, the subject and an approver of another level are excluded. Notices are in-app only, to exact candidates; no money in snapshots, notices or audit.
- Tests: `Approval/` (harness `ApprovalHarness` runs the engine on the real unit of work over EF in memory).

## Tests (keep them small)

- Write only unit tests for the main cases of a change: the normal path and the one or two rules that matter most (money, permission, state change). No exhaustive edge-case or permutation suites and no duplicated coverage unless the user asks. Existing protected suites stay green.
