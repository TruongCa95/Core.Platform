# Phase 2 — Employee Work Schedule Management

## Objective
Introduce a dedicated Work Schedule domain **next to**, not instead of, existing Teaching Schedule. The current system is centered on teacher classes; support work for receptionist, sales, administration, accounting, teaching assistant, manager and future positions.

## Capabilities
- Manage reusable named shifts (start/end, break, overnight, time zone, active dates) within appropriate tenant/center scope.
- Assign employees to dated shifts; support weekly recurring schedules with effective dates, exceptions, substitutions, cancellations and multiple shifts in a day.
- Daily/weekly/monthly views; employees see their permitted own schedules, managers edit within permitted centers.
- Model location/center and **assignment** for each shift. Support flexible and manual work without requiring fictitious teaching classes.
- Detect conflicting/overlapping teaching and work schedules as a reviewable warning; do not automatically erase or double-pay either source.
- Manage schedule updates after attendance generation through defined reconciliation rules and audit logs; finalized records never silently change.
- Track holiday/leave information if existing modules provide it; otherwise define integration boundaries and ask before introducing new leave management.

## Integration Boundaries
- Teaching schedules stay in existing module and retain class/room/teacher-specific rules.
- Work shifts generate **expected attendance** via a stable source key, distinct from actual verified work and later payroll eligibility.
- Use existing calendar and design system components when possible.

## Tests
- Recurring schedule over month boundaries, overnight shifts, time zones, cancellation, empty schedules, repeated job runs, multi-center assignments, permission checks and schedule changes after finalization.

## Phase-Specific Review Gates
**Plan gate:** Provide data model, screens, API, generation/reconciliation strategy (with examples), and compatibility analysis. **STOP for user approval.**
**Implementation gate:** Demonstrate creation/editing/viewing shifts and authorization; report regression tests. **STOP for user acceptance.**
