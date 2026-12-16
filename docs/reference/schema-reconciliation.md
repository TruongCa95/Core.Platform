# F1 — EF Core schema reconciliation

Status: done locally on 2026-12-14. Must be repeated on staging and production copies before deploying.
Reference: the live `timesheet` schema (assumption A9). The July SQL dumps are out of date and are not used.

## Method

Three schemas were compared by column (type, nullability, default, extra, collation), index and foreign key, using
`information_schema`. Tables owned by the Java Auth service and manual backup tables were excluded.

| Schema | How it was produced |
|---|---|
| **Live** | Structure of the local `timesheet` database (no data read) |
| **Migrations** | Empty database `timesheet_migcheck`, then `dotnet ef migrations script` applied |
| **Model** | Empty database, then `dotnet ef dbcontext script` (what the EF model describes) |

`dotnet ef migrations has-pending-model-changes`: **no changes**. The model and the snapshot already agree.

## Finding 1 — objects in live that no migration creates (fixed)

A database built from migrations lacked these, so the application could not run against a fresh database:

| Object | Live definition |
|---|---|
| `ClassRooms.TeacherId` | `char(36) NOT NULL` |
| `ClassRooms.ClassCode` | `varchar(25) NOT NULL` + unique index `ClassCode_UNIQUE` (migrations: `longtext`, no index) |
| `StudentClasses.TeacherId` | `char(36) NULL` |
| `TimeSheets.TeacherId` | `char(36) NULL` |
| `TimeSheets.Ki` | `varchar(1) NULL DEFAULT 'B'` |
| `TimesheetReviews` | whole table |
| `timesheetschedules` | whole table |

The fix is migration `20261214000000_ReconcileLiveSchema`:
- It creates each missing object with the exact live definition, only when it is missing. On live it changes nothing.
- It never invents data. `ClassRooms.TeacherId` (required, no safe default) is added only to an empty table; on a populated table without it, the migration aborts.
- `Down` is intentionally empty: on live these objects hold data.
- The model and snapshot are not changed.

Verification, all run locally:

| Check | Result |
|---|---|
| Fresh database from all migrations vs live | **Identical** (202 column/index/FK rows) |
| Copy of live structure + history, then only the new migration | **Unchanged**, migration recorded |
| Populated `ClassRooms` without `TeacherId`, then the new migration | **Aborted**, no column added, migration not recorded |
| `has-pending-model-changes` | No changes |

CI keeps this true. `Tests/TimeSheetManagement.Tests/Schema/live-schema.reference.txt` holds the live structure. The schema test (F3) builds a database from migrations and compares it with that file.

## Finding 2 — model differs from live (not changed; decision needed)

These are behaviour-relevant, so Phase F (no behaviour change) leaves them alone. Each needs an explicit decision and its own migration or configuration change.

| Table.column | Live | Model | Risk |
|---|---|---|---|
| `ClassRooms.TeacherId` | NOT NULL, no index | nullable, indexed | Inserting a class without a teacher fails at the database. Index missing on a hot filter column. |
| `TimesheetReviews.StudentId`, `TimesheetId` | nullable, **no FKs**, no indexes | required, FK `ON DELETE CASCADE`, indexed | Orphaned reviews possible; full scans on lookups. Adding the FKs needs an orphan check first. |
| `TimesheetReviews` audit columns | `varchar(255)`, `datetime` with DB defaults | `longtext`, `datetime(6)` | Precision loss (seconds). Harmless otherwise. |
| `timesheetschedules` | `date`/`time`, nullable `Status`/`IsActive`/audit, no indexes | `datetime(6)`/`time(6)`, required, 3 indexes | NULL in a column the model treats as required throws on read. Missing indexes. |
| `SalaryRooms.Money` | `decimal(65,30)` | `decimal(18,4)` | None for reads. |
| `TimeSheets` | no index on `Date` | `IX_TimeSheets_Date` | Performance only. |
| `TimeSheets.Ki`, `TimeSheets.TeacherId` | exist | not mapped | Not visible to the API. `TeacherId` may matter for ownership evidence (F5). |
| DB defaults (`Allowance`, `Level`, `Status`, `NumberOfStudent`) | `DEFAULT 0` | no default | None (EF always sends values). |

## Finding 3 — collation mismatch on reference columns (blocks Phase 4)

Primary keys are `char(36) ascii_general_ci`. Several columns that reference them are `char(36) utf8mb4_0900_ai_ci`:
- `ClassRooms.TeacherId`
- `ClassRoomTimeSheets.TeacherId`
- `StudentClasses.TeacherId`
- `TimeSheets.TeacherId`
- every column of `TimesheetReviews` and `timesheetschedules`, including `Id`, `StudentId`, `TimesheetId`, `ClassroomId` and `TeacherId`

MySQL **refuses foreign keys between columns with different collations**. Joins across them also cannot use indexes efficiently.

Consequence: Phase 4 composite tenant foreign keys (for example `timesheetschedules(TenantId, ClassroomId) → ClassRooms(TenantId, Id)`) cannot be created until these columns are converted to `ascii_general_ci`.

Add that conversion as a separate, approved migration step to the Phase 4 plan, after an orphan and format check (every value must be a valid GUID).

## Other tables found in live

- **Java Auth tables:** `users`, `roles`, `userroles`, `permissions`, `rolepermissions`, `tenants`, `refreshtokens`, `passwordresettokens`. These are owned by the Java service (F2 Flyway baseline), not by EF.
- **Manual backups:** `classroomtimesheets_level_backup`, `classroomtimesheets_teacherid_backup`. These are not part of either service. Add them to the F5 ownership register (decision X: archive/delete) by their data owner.

## Repeat on staging and production

Run the same comparison on a copy of each environment before deploying `ReconcileLiveSchema`:

1. Dump the structure.
2. Run the `information_schema` queries.
3. Compare with `live-schema.reference.txt`.

Any difference must be explained before the migration runs there.
