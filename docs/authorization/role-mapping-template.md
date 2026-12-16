# Role → permission mapping (decision D20): template for sign-off

**Every cell starts empty, and empty means "not granted".** No role gets anything without a signed mapping. That
includes ADMIN, DIRECTOR and MANAGER: no blanket grants, and "privileged" does not mean "everything".

The seed script for Phase 2 is generated **only** from the signed version of this file. It is kept under version
control together with the approval reference. Enforcement (Phase 2) starts only after:
- this mapping is seeded;
- the dry-run report (each user's access today vs under the mapping) has been reviewed.

**How to fill in:** put `✓` in a cell to grant it.
- Module access and the action are **both** required: an action without its module's `.ACCESS` does nothing.
- **D24:** tick one option. ☐ one shared template applied to every tenant ☐ a separate copy per tenant. If per tenant, copy this file once per tenant and name the tenant at the top.
- Add a column for every other role code that exists. Run the query at the end of this file to list them.

The "Today" column describes how the code behaves now. **It is information, not a recommendation.** All
`[HasPermission]` checks in the business API are currently commented out, and `IsFullAccess` is hard-wired to
`true` (finding H4). So today any authenticated user of an allowed tenant can call every business endpoint and
sees every row.

## 1. Business API (.NET)

| Permission | Today | ADMIN | DIRECTOR | MANAGER | TEACHER | TEACHING_ASSISTANT |
|---|---|---|---|---|---|---|
| **TIMESHEET.ACCESS** | anyone authenticated | | | | | |
| TIMESHEET.VIEW | anyone; sees all rows | | | | | |
| TIMESHEET.CREATE | anyone | | | | | |
| TIMESHEET.UPDATE | anyone; locked months only for ADMIN/SYSTEM_ADMIN/DIRECTOR/MANAGER | | | | | |
| TIMESHEET.DELETE | anyone; same lock rule | | | | | |
| TIMESHEET.SCHEDULE_VIEW | anyone; sees all rows | | | | | |
| TIMESHEET.SCHEDULE_MANAGE | anyone | | | | | |
| TIMESHEET.CLOSING_VIEW | month status: anyone; teachers' submissions: ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER | | | | | |
| TIMESHEET.PERIOD_LOCK | ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER (service check) | | | | | |
| TIMESHEET.SUBMIT | non-privileged users, own month | | | | | |
| TIMESHEET.FINALIZE | ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER | | | | | |
| TIMESHEET.REOPEN | ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER | | | | | |
| **CLASSROOM.ACCESS** | anyone authenticated | | | | | |
| CLASSROOM.VIEW | anyone | | | | | |
| CLASSROOM.CREATE | anyone | | | | | |
| CLASSROOM.UPDATE | anyone | | | | | |
| CLASSROOM.DELETE | anyone | | | | | |
| **STUDENT.ACCESS** | anyone authenticated | | | | | |
| STUDENT.VIEW | anyone; sees all rows | | | | | |
| STUDENT.CREATE | anyone | | | | | |
| STUDENT.UPDATE | anyone | | | | | |
| STUDENT.DELETE | anyone | | | | | |
| **PAYROLL.ACCESS** | anyone authenticated | | | | | |
| PAYROLL.KPI_VIEW | anyone | | | | | |
| PAYROLL.KPI_MANAGE | anyone | | | | | |
| PAYROLL.KPI_CONFIG_VIEW | anyone | | | | | |
| PAYROLL.KPI_CONFIG_MANAGE | anyone | | | | | |
| PAYROLL.SALARY_RATE_VIEW | anyone | | | | | |
| PAYROLL.SALARY_RATE_MANAGE | anyone | | | | | |
| **NOTIFICATION.ACCESS** | anyone authenticated | | | | | |
| NOTIFICATION.INBOX_READ | anyone, own inbox | | | | | |
| NOTIFICATION.ANNOUNCEMENT_VIEW | ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER (service check) | | | | | |
| NOTIFICATION.ANNOUNCEMENT_SEND | ADMIN, SYSTEM_ADMIN, DIRECTOR, MANAGER (service check) | | | | | |
| NOTIFICATION.ANNOUNCEMENT_RECALL | same as send | | | | | |

## 2. Auth service (Java)

| Permission | Today | ADMIN | DIRECTOR | MANAGER | TEACHER | TEACHING_ASSISTANT |
|---|---|---|---|---|---|---|
| **USER_ADMIN.ACCESS** | admin panel shown to ADMIN, MANAGER, DIRECTOR | | | | | |
| USER_ADMIN.VIEW | any member of the tenant (also used by the schedule dashboard) | | | | | |
| USER_ADMIN.CREATE | ADMIN | | | | | |
| USER_ADMIN.UPDATE | ADMIN | | | | | |
| USER_ADMIN.STATUS | ADMIN | | | | | |
| USER_ADMIN.PASSWORD_RESET | ADMIN | | | | | |
| USER_ADMIN.DELETE | ADMIN | | | | | |
| **AUTHZ_ADMIN.ACCESS** | admin panel shown to ADMIN, MANAGER, DIRECTOR | | | | | |
| AUTHZ_ADMIN.ROLE_VIEW | any member of the tenant | | | | | |
| AUTHZ_ADMIN.ROLE_CREATE | ADMIN | | | | | |
| AUTHZ_ADMIN.ROLE_UPDATE | ADMIN | | | | | |
| AUTHZ_ADMIN.PERMISSION_VIEW | any member of the tenant | | | | | |

`PLATFORM.*` permissions are not in this table. They exist only in the platform tenant, for SYSTEM_ADMIN, and are assigned by an operator script (Phase 3), never by a tenant.

## 3. Field grants (Phase 6)

Each field is **R** (read) or **W** (write, which requires R), or left empty (hidden). Hidden fields are returned
as `null` (D12).

| Field | Today | ADMIN | DIRECTOR | MANAGER | TEACHER | TEACHING_ASSISTANT |
|---|---|---|---|---|---|---|
| TIMESHEET.TIMESHEET.ALLOWANCE | visible to anyone | | | | | |
| TIMESHEET.TIMESHEET.SALARY (derived, R only) | visible to anyone | | | | | |
| TIMESHEET.TIMESHEET.TOTAL_SALARY (derived, R only) | visible to anyone | | | | | |
| TIMESHEET.TIMESHEET.KPI_FACTOR (derived, R only) | visible to anyone | | | | | |
| TIMESHEET.REVIEW.REVIEW | visible to anyone | | | | | |
| TIMESHEET.REVIEW.PROGRESS | visible to anyone | | | | | |
| CLASSROOM.CLASSROOM.ALLOWANCE | visible to anyone | | | | | |
| STUDENT.STUDENT.REVIEW | visible to anyone | | | | | |
| PAYROLL.KPI.KPI | visible to anyone | | | | | |
| PAYROLL.KPI_CONFIG.FACTOR | visible to anyone | | | | | |
| PAYROLL.SALARY_RATE.MONEY | visible to anyone | | | | | |
| PAYROLL.SALARY_RATE.CALCULATED_SALARY (derived, R only) | returned to other modules | | | | | |

## 4. Data scopes (Phase 5)

Write one scope type per cell, chosen from the resource's supported list. Empty means no rows. ALL always means all
records **within the tenant**. DEPARTMENT is supported nowhere until D11 defines it.

| Resource | Supported | ADMIN | DIRECTOR | MANAGER | TEACHER | TEACHING_ASSISTANT |
|---|---|---|---|---|---|---|
| TIMESHEET.TIMESHEET | ALL, OWN, ASSIGNED, LOCATION | | | | | |
| TIMESHEET.SCHEDULE | ALL, OWN, LOCATION | | | | | |
| TIMESHEET.SUBMISSION | ALL, OWN | | | | | |
| TIMESHEET.REVIEW | ALL, OWN | | | | | |
| CLASSROOM.CLASSROOM | ALL, OWN, LOCATION | | | | | |
| STUDENT.STUDENT | ALL, ASSIGNED | | | | | |
| PAYROLL.KPI | ALL, OWN | | | | | |
| PAYROLL.KPI_CONFIG | ALL | | | | | |
| PAYROLL.SALARY_RATE | ALL | | | | | |
| NOTIFICATION.INBOX | OWN | | | | | |
| NOTIFICATION.ANNOUNCEMENT | ALL, OWN | | | | | |

## 5. Existing permission codes (one-time rename, D22)

The old business-API codes map like this (defined in code, in each module's `LegacyCodes`):

| Old code | New codes |
|---|---|
| `timesheet:read` | TIMESHEET.ACCESS, TIMESHEET.VIEW, TIMESHEET.SCHEDULE_VIEW |
| `timesheet:write` | TIMESHEET.ACCESS, TIMESHEET.CREATE, TIMESHEET.UPDATE, TIMESHEET.DELETE, TIMESHEET.SCHEDULE_MANAGE |
| `classroom:read` | CLASSROOM.ACCESS, CLASSROOM.VIEW |
| `classroom:write` | CLASSROOM.ACCESS, CLASSROOM.CREATE, CLASSROOM.UPDATE, CLASSROOM.DELETE |
| `student:read` | STUDENT.ACCESS, STUDENT.VIEW |
| `student:write` | STUDENT.ACCESS, STUDENT.CREATE, STUDENT.UPDATE, STUDENT.DELETE |

The codes stored in the Auth `Permissions` table were not read (row data). List them, together with the roles that
hold them, with the query below. Then add a row to this table for every code not listed above. The rename never
grants anything by itself: the signed matrix above decides.

```sql
-- Read-only. Lists role codes and the permission codes each role holds, per tenant (no user data).
SELECT t.Slug AS tenant, r.Code AS role, r.IsSystem, p.Code AS permission
FROM roles r
JOIN tenants t ON t.Id = r.TenantId
LEFT JOIN RolePermissions rp ON rp.RoleId = r.Id
LEFT JOIN Permissions p ON p.Id = rp.PermissionId
WHERE r.IsDeleted = 0
ORDER BY t.Slug, r.Code, p.Code;
```

## Approval

| | Name | Role | Date | Reference |
|---|---|---|---|---|
| Prepared by | | | | |
| Approved by (business) | | | | |
| Approved by (security) | | | | |
