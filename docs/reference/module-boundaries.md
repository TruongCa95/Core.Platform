# Module boundaries

Core.Platform is a modular monolith. The goal is that a module (Payroll first) can later run as its own service
without rewriting its business code. That needs one rule: **a module uses only its own tables; another module's data
is reached through that module's `Contracts`.**

The rule is checked by `Tests/TimeSheetManagement.Tests/Architecture/ModuleBoundaryTests.cs`:

- every repository of `IUnitOfWork` has an owner (a new table must be assigned to a module);
- no module starts using another module's table (the existing cases are listed as known violations);
- a fixed violation must be taken off the list, so the list only shrinks;
- a module references another module only through `Modules.<Other>.Contracts`.

## Who owns which table

| Module | Tables (repositories of `IUnitOfWork`) |
|---|---|
| Classroom | `Classrooms` |
| Student | `Students`, `StudentClasses` (enrolments) |
| Timesheet | `TimeSheets`, `ClassRoomTimeSheets`, `TimesheetReviews`, `TimeSheetSchedules`, `TimesheetPeriods`, `TimesheetSubmissions` |
| Payroll | `Salaries`, `KPICriterias`, `KPIScales`, `TeacherClassMonthlyKPIs`, `TaxContractTypes`, `TaxRules`, `TeacherTaxProfiles`, `PayrollPayments`, `RevenueEntries`, `KpiChangeRequests`, `PayrollAdjustments` |
| Organization | `Positions`, `Employees`, `EmployeeAssignments` |
| WorkSchedule | `WorkShifts`, `WorkScheduleRules`, `WorkScheduleEntries`, `WorkConflictReviews` |
| Approval | `ApprovalProcessSettings`, `ApprovalDefinitions`, `ApprovalDefinitionVersions`, `ApprovalLevels`, `ApprovalInstances`, `ApprovalInstanceUnits`, `ApprovalTasks`, `ApprovalTaskCandidates`, `ApprovalActions`, `ApprovalShadowRuns` |
| Audit | `AuditEntries` |
| Notification | `Notifications`, `Announcements` |

Users, roles and permissions belong to the auth service. Core reads them only through `IUserDirectory`, implemented by
`Infrastructure/Identity/AuthServiceUserDirectory`, which calls the auth service's internal directory API
(`/internal/directory/**`, scope `directory.read`; done 2026-12-16). Core no longer reads any auth table, so the auth
database can be split off without changes here.

## Project references (no cycles allowed)

```
Timesheet ──> Classroom
Timesheet ──> Payroll ──> Classroom
Timesheet ──> Student ──> Classroom
Timesheet ──> Organization   (Organization references no module; Timesheet implements its ports ITeachingHistorySource, ITimesheetUserSource)
Audit ──> Organization   (Audit reads who has a login through IEmployeeAssignmentSource; every other module records changes through IAuditTrail in BuildingBlocks and never references Audit)
Timesheet ──> WorkSchedule ──> Organization   (WorkSchedule reads staff through IEmployeeAssignmentSource; Timesheet implements ITeachingScheduleSource to flag overlaps with teaching)
Approval references no module (an owning module references Modules.Approval.Contracts and implements IApprovalProcess + IApprovalBusinessAdapter; Timesheet does so in Gate C)
Classroom, Organization, Notification, Approval: no module references
```

So a module cannot simply call a module that depends on it. Where the data flows "against" the references, the
consumer defines the interface it needs in its own `Contracts` (a port) and the owner implements it (dependency
inversion). When Payroll becomes a service, only that implementation changes (an HTTP client instead of an in-process
class); Payroll's handlers stay as they are.

## Known violations and how each will be removed (step 2)

14 module -> table pairs, 27 places in the code (2026-12-15). All 14 pairs are removed (2026-12-15): no module reads another module's table any more, and the known-violations
list in the test is empty. Keep it that way: a new need goes through the owner's Contracts.

### Payroll: done (2026-12-15)

Payroll now reads no other module's table. `IPayrollTimesheetSource` (Payroll.Contracts) is implemented by
`Modules/Timesheet/Application/Services/PayrollTimesheetSource.cs`; `IClassroomQueries` (Classroom.Contracts) by
`Modules/Classroom/Application/Services/ClassroomQueries.cs`. To run Payroll as a service, implement these two with
HTTP clients to the Timesheet and Classroom APIs.

| Uses | Where | Fix |
|---|---|---|
| `TimeSheets`, `ClassRoomTimeSheets`, `Classrooms` | `MonthlyPayrollCalculator` (sessions of a month) | Port `IPayrollTimesheetSource.GetSessionsAsync(from, to, teacherId)` in **Payroll.Contracts**, implemented by Timesheet |
| `TimesheetSubmissions` | `ApprovePayroll`, `GetPayrollReport` (closing state) | Same port: `GetClosingStatusesAsync(year, month)` |
| `TimesheetPeriods` | `TaxVersions.LockedMonthsAsync` (closed months) | Same port: `GetLockedMonthsAsync()` |
| `Classrooms` | revenue entry and report (class code/name), monthly KPI (class is active) | `IClassroomQueries` in **Classroom.Contracts** (Payroll may reference Classroom: no cycle) |

### Timesheet: done (2026-12-15)

Timesheet now reads no other module's table: classes through `IClassroomQueries`, students and enrolments through
`IStudentQueries` (Student.Contracts), salary rates and KPI factors through `IPayrollRates`, and whether a month's pay is
approved through `IPayrollPaymentQueries` (Payroll.Contracts). The Chấm công page and the payroll report now use the same
`SessionRates` table, so they cannot drift apart.


| Uses | Where | Fix |
|---|---|---|
| `Salaries`, `TeacherClassMonthlyKPIs` | `GetListTimesheet` computes pay itself | Use Payroll's `Contracts` (session rate and KPI factor), the same arithmetic as the payroll report |
| `PayrollPayments` | `ReopenTimesheetMonth` (is the pay approved?) | `IPayrollPaymentQueries.IsApprovedAsync(teacher, year, month)` in **Payroll.Contracts** |
| `Classrooms` | schedule list, month list, auto-created sessions, student-count validator | `IClassroomQueries` in **Classroom.Contracts** |
| `Students`, `StudentClasses` | student-count validator (enrolled students) | `IEnrolmentQueries` in **Student.Contracts** (Timesheet gets a reference to Student: no cycle) |

### Classroom: done (2026-12-15)

A class change no longer edits other modules' tables; it raises in-process events (Classroom.Contracts):

| Event | When | Handled by |
|---|---|---|
| `ClassroomLevelChanged` | the level changes | Timesheet: sessions taught up to today keep the old level, so they are not re-priced |
| `ClassroomTeacherChanged` | a teacher is set | Student: the class's active enrolments get the teacher |
| `ClassroomDeleted` | the class is removed | Student: the class's enrolments end |

The events are MediatR notifications published inside the request, before `CompleteAsync`: the handlers only stage
changes, so they are saved together with the class change (one save). A message broker is only needed once a module
runs elsewhere.

## Not planned now (on purpose)

Separate DbContext / schema / migrations per module, an outbox and a message broker, and splitting each module into
several projects. These add cost every day and pay off only when a module really moves to its own service; the step
above is what makes that move cheap when it comes.
