# Tenant ownership register (Phase 4 gates; decisions D16)

**No TenantId backfill may run until every gate below is met.** Every table starts as **Pending**; nothing has
been classified in advance.

> **Status 2026-12-17.** The data owner stated that all existing business data belongs to ONE tenant, and that the
> shared catalogs (salary rates, KPI criteria and scale, tax contract types and rules) become per-tenant copies
> (decision **C**). The code is done: `TenantId` on every table (migration `AddTenantIsolation`), query filters, and
> `database/maintenance/assign_existing_data_to_tenant.sql` for the one-tenant backfill. The table below is still
> to be signed, and gates 1 to 5 still apply before the script runs on a real database: run it on a copy first, with a
> backup, and have a second person approve.

For each table, the data owner picks one decision:

| Code | Decision | What happens |
|---|---|---|
| **T** | tenant-owned | gets a `TenantId` |
| **G** | global reference data | no `TenantId`; only the platform can edit it |
| **C** | copied per tenant | each tenant gets its own copy, then treated as T |
| **X** | delete or archive | |

## Gates

1. **Ownership report.** Run [tenant-ownership-report.sql](../../database/reports/tenant-ownership-report.sql) on a copy of production and attach the output. It is read-only.
2. **Sign-off.** Every row below has a decision and a named signer.
3. **Overrides.** Every row listed in section 3 of the report (ORPHAN, UNRESOLVED, CONFLICT, RESOLVED_WITH_ORPHAN), in a T or C table, has an approved `ownership_overrides` entry: `table, id, tenantId, approvedBy, reason`.
4. **Rehearsal.** The backfill runs on a copy of production and passes verification:
   - no NULL `TenantId`;
   - every child row has its parent's tenant;
   - every referenced user belongs to the row's tenant.
5. **Backup and approval.** A backup is taken, and a second person approves the runbook.

## Register

| Table | Possible evidence (to confirm, not assume) | Decision | Owner / signer | Report: rows needing a decision | Overrides approved |
|---|---|---|---|---|---|
| Announcements | own `TenantId` column (checked against `tenants`) | Pending | | | |
| Notifications | `RecipientUserId → Users.TenantId` | Pending | | | |
| ClassRooms | `TeacherId → Users.TenantId` | Pending | | | |
| timesheetschedules | `TeacherId` and `ClassroomId` (must agree) | Pending | | | |
| TimesheetSubmissions | `TeacherId` | Pending | | | |
| ClassRoomTimeSheets | `ClassRoomId`; `TeacherId` when set (must agree) | Pending | | | |
| TimeSheets | every `ClassRoomTimeSheets` link; live-only `TeacherId` (must agree) | Pending | | | |
| TimesheetReviews | `TimesheetId` and `StudentId` (must agree) | Pending | | | |
| StudentClasses | `ClassId`; `TeacherId` when set | Pending | | | |
| Students | through `StudentClasses`; may span tenants or have no class | Pending | | | |
| TeacherClassMonthlyKPIs | `ClassroomId` | Pending | | | |
| TimesheetPeriods | none (unique on Year, Month across all tenants) | Pending | | all rows | |
| SalaryRooms | none | Pending | | all rows | |
| KPICriterias | none (seeded in code with `HasData`) | Pending | | all rows | |
| KPIScales | none (seeded in code with `HasData`) | Pending | | all rows | |
| classroomtimesheets_level_backup | manual backup, not used by any code | Pending (X?) | | | |
| classroomtimesheets_teacherid_backup | manual backup, not used by any code | Pending (X?) | | | |
| `CreatedBy` (all tables) | username, unique only per tenant | supporting evidence only, never enough alone | — | — | — |

## Before Phase 4 composite foreign keys

See [F1 finding 3](../reference/schema-reconciliation.md#finding-3--collation-mismatch-on-reference-columns-blocks-phase-4). Several reference columns use a different collation from the keys they reference, and MySQL refuses foreign keys between them. Their conversion must be approved and run before the composite tenant foreign keys.

## Manual check (not in the report)

The report treats a deleted or disabled **user** as valid evidence. Before signing, the owner checks whether rows
attributed through such users should go to that user's tenant. Section 5 of the report lists rows whose **tenant**
is deleted or inactive.

## Approval

| Table group | Owner (named by you) | Signature | Date |
|---|---|---|---|
| Timesheet tables | | | |
| Classroom and student tables | | | |
| Payroll and KPI tables | | | |
| Notification tables | | | |
| Override mappings (all tables) | | | |
