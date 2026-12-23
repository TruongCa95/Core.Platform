# Phase 5 — Payroll Calculation, Review & Finalization

## Goal
One tenant-level payroll statement per employee per period, with separate, traceable line items for center and position. Reuse existing teaching-rate calculations and approved attendance; do not infer that finalized attendance is already finalized payroll.

## Requirements
- Payroll calculation based on **approved/finalized eligible work** (confirm existing rule and periods) plus versioned compensation agreements and teaching rates.
- Line items: base salary, teaching per session, excess teaching, shift/hour pay, permitted allowance/adjustment, legally vetted overtime, and deductions only if authorized/configured.
- Physical hours and payable items are separate: overlapping schedules cannot artificially inflate elapsed hours, but independently owed session fees must not be silently suppressed.
- Multiple centers: attributable line items and center cost allocation, tenant-level employee consolidation; permissions prevent center managers reading confidential pay from other centers.
- Draft -> reviewed -> approved -> finalized states, correction/reversal mechanism, change logs, immutable calculation snapshots and idempotent reruns.
- Recalculation preview compares changed input/policy and flags impact; never edit finalized pay in place.
- Export/report fields restricted by role; precision, rounding, currency, period cutoff and audit requirements discovered and specified before coding.
- Implement exclusions/integration points for taxes, social insurance, benefits and bank payment if they are not established in the current product. Do not claim compliance or auto-calculate statutory entitlements without verified jurisdiction-specific rules.

## Acceptance Examples
- Per-session teacher monthly fee remains equal to approved sessions' existing dynamic rates.
- Fixed-salary teacher under quota follows approved center rule, not arbitrary automatic proration.
- Fixed-plus-excess teacher receives traceable base plus excess session/hour line items under approved selection algorithm.
- Teacher/receptionist across centers has one tenant pay statement and separable cost allocations.
- Historical payroll unchanged after rate/config changes.

## Phase-Specific Review Gates
**Plan gate:** Demonstrate example payslips, rounding, authorization matrix, snapshot and reversal design. **STOP for user approval.**
**Implementation gate:** Present verified calculations, security tests and manual review checklist. **STOP for user acceptance.**
