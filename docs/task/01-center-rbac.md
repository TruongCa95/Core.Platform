# Phase 1 — Center-Scoped Authorization & Shared Employees

## Scope
Preserve existing tenant isolation. Within a tenant, employees may work at multiple centers, with center-specific job assignments and independent access permissions. Audit current center model and existing user/teacher/employee representation before designing migrations.

## Requirements
- One canonical employee/person identity **within a tenant**; multiple dated center/position assignments allowed (including overlapping assignments). Do not merge identities across tenants.
- Keep employment **positions** (teacher, receptionist, etc.) separate from permission **roles** (center manager, approver, payroll operator).
- Center-scoped user memberships and permission grants, with optional tenant-wide administrative grants. A person's work assignment must not itself grant administrative privileges.
- Managers can list, edit, approve and export only center-owned data within permission scope; tenant admins may have cross-center views within their tenant if explicitly authorized.
- Honor legitimate cross-center teacher scheduling and cross-center employee reports while guarding access to sensitive compensation.
- Protect API read/write paths, background jobs, reports, exports, and ID-based object access from insecure direct object references and tenant/center confusion.
- Center-specific teaching sessions, attendance sources and cost allocation must trace back to center; avoid blindly adding center IDs to tenant-global entities.

## Migration and Compatibility
- Trace ownership and foreign keys; propose safe membership/assignment backfill for old records.
- Do not assume every employee already belongs to exactly one center; list orphan/ambiguous rows for review rather than guessing.
- Use tenant-constrained foreign keys/validation, uniqueness scoped appropriately, effective dates, and safe indexes where supported.
- Maintain existing teacher and attendance APIs with compatible access semantics where possible.

## Test Cases
- Center A manager cannot request/update Center B records using modified ID or query params.
- Multi-center worker visible appropriately in both centers without duplicated employee identity.
- Tenant A identity cannot access or be assigned to Tenant B center.
- An employee position does not automatically grant manager permissions.
- Tenant admin and cross-center authorized user can access only their assigned scope.

## Phase-Specific Review Gates
**Plan gate:** Document exact entity ownership, permission matrix, affected routes/jobs, migration/backfill and regression tests. **STOP for user approval.**
**Implementation gate:** Show failing/passing authorization tests, changed files, migration effects, and unresolved assignments. **STOP for user acceptance.**
