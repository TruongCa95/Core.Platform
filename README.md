# Core.Platform

Modular monolith (.NET 8, ASP.NET Core, MediatR, EF Core + MySQL) for the timesheet / payroll platform.

## Layout

```
Core.Platform/      Host: Program.cs, middleware, MediatR + module wiring (no business controllers)
BuildingBlocks/     CQRS runners, pipeline behaviors, security, PagedResult, tenant/user context
SharedKernel/       Entities, enums, repository contracts shared by all modules
Domain/             IUnitOfWork contract
Infrastructure/     MySqlDBContext, repositories, UnitOfWork, migrations, AddInfrastructure()
Modules/
  Student/          Api/  Application/{Commands,Queries,Validators}  Contracts/  Infrastructure/
  Classroom/        (same shape)
  Timesheet/        timesheets + weekly schedules
  Payroll/          salaries, KPI criteria/scales, monthly KPI, salary calculation
  Auth, Teacher, Course, Notification   (empty placeholders)
Tests/
```

Rules of thumb

- A module owns its controllers (`Api/`), handlers, validators and DTOs (`Contracts/`). Namespaces match
  folders: `Modules.<Module>.Application.Commands.<UseCase>`, `Modules.<Module>.Contracts`.
- Modules may depend on another module's `Contracts` only (e.g. Timesheet -> `Modules.Classroom.Contracts`,
  `Modules.Payroll.Contracts`). Never on another module's `Application` namespace.
- The host registers MediatR once (`Core.Platform/ServiceCollection.cs`); modules only register their own
  validators/services in `Add<Module>Module()`.
- Infrastructure does not reference modules.
- Public routes keep the legacy `api/TimeSheets/...` prefix so existing clients are unaffected.

Not split yet: all entities live in `SharedKernel` and all modules share one `MySqlDBContext` / `IUnitOfWork`.

## Database indexes

`MySQL/scripts/add_query_indexes.sql` adds the indexes declared in `MySqlDBContext` (timesheet date,
schedule date/teacher/classroom, classroom teacher). It is a script, not an EF migration, because the
model snapshot is behind the live schema; reconcile that before generating the next migration.
