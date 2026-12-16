# Role → permission mapping (D20): DRAFT for review and sign-off

**Status: DRAFT, not approved. Nothing in this file has been granted to anyone.**

> **Optional since Phase 3.** The ADMIN role is now a system role and holds every permission. All other roles can be
> configured on the "Ma trận phân quyền" screen. Use this file only if you want one signed starting point for every
> tenant. The ADMIN column below is then informational: the seed skips nothing, but ADMIN holds everything anyway.
Phase 2 enforcement can start only after this mapping is signed (section 4), seeded, and the dry run reviewed.

- **D24:** one shared template. On seeding, every tenant's role with the code in a column heading gets the ticked
  permissions. A tenant administrator can later change their own tenant's roles (Phase 3 adds the "grant only what
  you hold" rule).
- **Cells:**
  - `✓` means grant;
  - empty means not granted;
  - `?` means a business decision is still needed.

  The seed generator refuses to run while any `?` is left or the approval table is incomplete.
- **Module access AND the action are both required.** An action ticked without its module's `.ACCESS` row opens
  nothing.
- **"Today"** says how the code behaves now, for information. Today all business endpoints are open to every
  signed-in user of an allowed tenant; only the rows marked "privileged" are limited to ADMIN, SYSTEM_ADMIN,
  DIRECTOR and MANAGER.
- **How the draft was made:** it was proposed by Claude from what each screen calls (section 3). The draft:
  - keeps today's behaviour for the privileged roles;
  - limits teachers to the screens they use;
  - marks every widening or narrowing that needs a decision with `?`.
- **Data scope comes in Phase 5.** Until then, a permission to view rows sees every row of the tenant. For example,
  a teacher with `TIMESHEET.VIEW` sees all teachers' timesheets, as today.

## 1. Business API (.NET)

| Permission | Today | ADMIN | DIRECTOR | MANAGER | TEACHER | TEACHING_ASSISTANT |
|---|---|---|---|---|---|---|
| TIMESHEET.ACCESS | anyone | ✓ | ✓ | ✓ | ✓ | ✓ |
| TIMESHEET.VIEW | anyone; all rows | ✓ | ✓ | ✓ | ✓ | ✓ |
| TIMESHEET.CREATE | anyone | ✓ | ✓ | ✓ | ✓ | ✓ |
| TIMESHEET.UPDATE | anyone; locked months privileged only | ✓ | ✓ | ✓ | ✓ | ✓ |
| TIMESHEET.DELETE | anyone; locked months privileged only | ✓ | ✓ | ✓ | ✓ | ? |
| TIMESHEET.SCHEDULE_VIEW | anyone; all rows | ✓ | ✓ | ✓ | ✓ | ✓ |
| TIMESHEET.SCHEDULE_MANAGE | anyone | ✓ | ✓ | ✓ | ? | ? |
| TIMESHEET.CLOSING_VIEW | anyone (month status, own state) | ✓ | ✓ | ✓ | ✓ | ✓ |
| TIMESHEET.SUBMISSION_VIEW | privileged | ✓ | ✓ | ✓ |  |  |
| TIMESHEET.PERIOD_LOCK | privileged (high-risk) | ✓ | ✓ | ? |  |  |
| TIMESHEET.SUBMIT | non-privileged (own month) |  |  |  | ✓ | ✓ |
| TIMESHEET.FINALIZE | privileged (high-risk) | ✓ | ✓ | ? |  |  |
| TIMESHEET.REOPEN | privileged (high-risk) | ✓ | ✓ | ? |  |  |
| TIMESHEET.LOCKED_EDIT | privileged | ✓ | ✓ | ✓ |  |  |
| CLASSROOM.ACCESS | anyone | ✓ | ✓ | ✓ | ✓ | ✓ |
| CLASSROOM.VIEW | anyone | ✓ | ✓ | ✓ | ✓ | ✓ |
| CLASSROOM.CREATE | anyone | ✓ | ✓ | ✓ |  |  |
| CLASSROOM.UPDATE | anyone | ✓ | ✓ | ✓ |  |  |
| CLASSROOM.DELETE | anyone | ✓ | ✓ | ? |  |  |
| STUDENT.ACCESS | anyone | ✓ | ✓ | ✓ | ✓ | ✓ |
| STUDENT.VIEW | anyone; all rows | ✓ | ✓ | ✓ | ✓ | ✓ |
| STUDENT.CREATE | anyone | ✓ | ✓ | ✓ | ? |  |
| STUDENT.UPDATE | anyone | ✓ | ✓ | ✓ | ? |  |
| STUDENT.DELETE | anyone | ✓ | ✓ | ? |  |  |
| PAYROLL.ACCESS | anyone | ✓ | ✓ | ✓ | ? |  |
| PAYROLL.KPI_VIEW | anyone | ✓ | ✓ | ✓ | ? |  |
| PAYROLL.KPI_MANAGE | anyone (high-risk) | ✓ | ✓ | ✓ |  |  |
| PAYROLL.KPI_CONFIG_VIEW | anyone | ✓ | ✓ | ✓ | ? |  |
| PAYROLL.KPI_CONFIG_MANAGE | anyone (high-risk) | ✓ | ✓ | ? |  |  |
| PAYROLL.SALARY_RATE_VIEW | anyone | ✓ | ✓ | ? |  |  |
| PAYROLL.SALARY_RATE_MANAGE | anyone (high-risk) | ✓ | ? |  |  |  |
| NOTIFICATION.ACCESS | anyone | ✓ | ✓ | ✓ | ✓ | ✓ |
| NOTIFICATION.INBOX_READ | anyone (own inbox) | ✓ | ✓ | ✓ | ✓ | ✓ |
| NOTIFICATION.ANNOUNCEMENT_VIEW | privileged | ✓ | ✓ | ✓ |  |  |
| NOTIFICATION.ANNOUNCEMENT_SEND | privileged | ✓ | ✓ | ✓ |  |  |
| NOTIFICATION.ANNOUNCEMENT_RECALL | privileged | ✓ | ✓ | ? |  |  |

## 2. Auth service (Java)

The Auth service's own endpoints still check the ADMIN role in its database until Phase 3, so seeding these changes
nothing yet. They are included so that Phase 3 starts from an approved mapping.

| Permission | Today | ADMIN | DIRECTOR | MANAGER | TEACHER | TEACHING_ASSISTANT |
|---|---|---|---|---|---|---|
| USER_ADMIN.ACCESS | admin panel shown to ADMIN, MANAGER, DIRECTOR | ✓ | ✓ | ✓ |  |  |
| USER_ADMIN.VIEW | any member (the schedule screen lists teachers) | ✓ | ✓ | ✓ | ✓ | ✓ |
| USER_ADMIN.CREATE | ADMIN | ✓ |  |  |  |  |
| USER_ADMIN.UPDATE | ADMIN | ✓ |  |  |  |  |
| USER_ADMIN.STATUS | ADMIN | ✓ |  |  |  |  |
| USER_ADMIN.PASSWORD_RESET | ADMIN | ✓ |  |  |  |  |
| USER_ADMIN.DELETE | ADMIN | ✓ |  |  |  |  |
| AUTHZ_ADMIN.ACCESS | admin panel shown to ADMIN, MANAGER, DIRECTOR | ✓ | ✓ | ✓ |  |  |
| AUTHZ_ADMIN.ROLE_VIEW | any member | ✓ | ✓ | ✓ |  |  |
| AUTHZ_ADMIN.ROLE_CREATE | ADMIN | ✓ |  |  |  |  |
| AUTHZ_ADMIN.ROLE_UPDATE | ADMIN | ✓ |  |  |  |  |
| AUTHZ_ADMIN.PERMISSION_VIEW | any member | ✓ | ✓ | ✓ |  |  |

Teachers: `USER_ADMIN.VIEW` is ticked because the schedule screen lists teachers through the user list. Without
`USER_ADMIN.ACCESS` it opens nothing until Phase 3 moves that screen onto its own permission.

`PLATFORM.*` is never part of a tenant mapping: it exists only in the platform tenant, for SYSTEM_ADMIN.

## 3. What each screen calls (basis for the draft)

| Screen | Endpoints | Permissions it needs |
|---|---|---|
| Quản Lý Lịch dạy | classrooms (view), schedules (view/manage), user list (Auth) | TIMESHEET.ACCESS, SCHEDULE_VIEW (+ SCHEDULE_MANAGE to edit), CLASSROOM.ACCESS/VIEW |
| Quản lý Chấm công | timesheets, month closing, classrooms, students | TIMESHEET.ACCESS/VIEW/CREATE/UPDATE/DELETE, CLOSING_VIEW, SUBMIT, CLASSROOM/STUDENT.ACCESS + VIEW |
| Báo cáo năm giáo viên | timesheets, students | TIMESHEET.ACCESS/VIEW, STUDENT.ACCESS/VIEW |
| Quản lý học sinh / lớp học | students, classrooms | STUDENT.\*, CLASSROOM.\* |
| Quản lý KPI tháng | KPI, criteria, scales, classrooms | PAYROLL.ACCESS, KPI_\*, KPI_CONFIG_\*, CLASSROOM.ACCESS/VIEW |
| Quản lý Khung lương | salary rates | PAYROLL.ACCESS, SALARY_RATE_\* |
| Quản lý thông báo | announcements | NOTIFICATION.ACCESS, ANNOUNCEMENT_\* |
| Notification bell (every user) | own inbox | NOTIFICATION.ACCESS, INBOX_READ |

## 4. Open decisions (`?` cells)

1. **TEACHER / TEACHING_ASSISTANT:**
   - May they create or change schedules (SCHEDULE_MANAGE)?
   - May teaching assistants delete timesheets?
   - May teachers add or edit students?
   - Should teachers see the KPI screen (read-only)?
2. **MANAGER:**
   - May managers lock, finalize and reopen months?
   - May they delete classrooms and students?
   - May they change KPI configuration?
   - May they view salary rates, and recall announcements?
3. **DIRECTOR:** may directors change salary rates?
4. Other role codes in your tenants (run the query in `role-mapping-template.md`, section 5): add a column for
   each, or confirm they get nothing.

## 5. Approval

| | Name | Role | Date | Reference |
|---|---|---|---|---|
| Prepared by | Claude (draft) | | 2026-12-14 | Phase 2 |
| Approved by (business) | | | | |
| Approved by (security) | | | | |
