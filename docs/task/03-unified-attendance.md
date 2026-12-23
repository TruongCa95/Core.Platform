# Phase 3 — Unified Attendance for Teaching and Other Work

## Existing Behavior to Preserve
Teaching schedule creates teacher attendance automatically; managers review/adjust and finalize attendance. Preserve existing attendance IDs/data, relevant workflows and semantics unless a migration proposal is explicitly approved.

## Unified Model
- Attendance source kinds: teaching session, work shift, fixed recurring assignment, manual event (map to existing nomenclature).
- Keep source-linked expected interval, confirmed actual interval, qualification/approval status, center ownership, editor/approver/audit trail distinct.
- State machine: expected -> submitted/confirmed -> approved/rejected -> finalized; adjust to existing states with documented mapping.
- Manager center-scoped list/filter/bulk review, manual adjustments with reasons, finalization by authorized payroll-period scope.
- Employees may see their own records including multi-center work, only as permitted.
- Idempotent generation keyed by tenant + source type + source ID + applicable occurrence/employee; enforce transaction/unique constraint or equivalent.
- Effective dates + time zones; canceled/rescheduled lessons, teacher substitutions, overnight shifts, zero-duration events, leave and holiday integration.
- If paired sessions/shifts overlap, retain factual evidence but calculate unique physical time as interval union where appropriate. Do not automatically discard independently payable teaching fees; compensation rules govern payable amounts.
- No edits to finalized records without explicit reopened correction/versioning workflow and audit event.

## Reporting
Teaching sessions/hours, other working hours, unique elapsed work time, pending approvals and finalized totals per authorized center and tenant aggregation (with clearly disclosed allocation).

## Tests
- Repeat generation is idempotent; teacher current behavior remains unchanged; cross-center user cannot approve another center; overlapping sessions correctly reported; approved and finalized state transitions enforced; cancellations and changes audited.

## Phase-Specific Review Gates
**Plan gate:** Inventory current attendance state machine; propose mapping, data migration and exact calculation/overlap semantics. **STOP for user approval.**
**Implementation gate:** Run teacher regression and multi-role/center tests. **STOP for user acceptance.**
