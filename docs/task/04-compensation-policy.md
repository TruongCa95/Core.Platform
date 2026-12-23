# Phase 4 — Compensation Rules & Teaching Quotas

## Non-Negotiable Existing Integration
Existing system calculates teacher fees **per teaching session**, using rate tables based on **class type and student count**. Do not replace, flatten or silently change those rates. Inspect whether the rate is determined by scheduled, attended or confirmed student count, and preserve behavior pending explicit decision.

## New Configurable Models
- `PER_SESSION`: same existing approved teaching-session rate lookup and eligibility logic.
- `FIXED_SALARY`: fixed amount per payroll period with configurable quota treatment.
- `FIXED_PLUS_EXCESS`: base salary covers defined teaching quota, excess teaching has separately configured compensation.
- Potential additional position schemes: `HOURLY`, `PER_SHIFT`, monthly salary plus separately configured job allowance, subject to explicit phase scope.
- Teaching quota measured in **sessions or hours** with period, rounding/partial session and calendar rules explicitly defined.
- Separate SLA/performance **minimum quota** from **hours/sessions included in base pay** and **excess payment threshold**; they need not be equal.
- **Under quota:** each center configurable policy (e.g., full base, allowed adjustment, manager review), with reason codes (unassigned classes, cancelation, leave, teacher absence). Never auto-deduct pay without approved business/legal policy.
- **Excess quota:** each center configurable method: fixed rate per excess hour/session, existing teaching-rate engine for qualifying sessions, multiplier of teaching-rate amount, or disabled. Preserve exact session attribution and handle threshold crossing a session.
- Policies may default at tenant, override at center and at employee/position agreement, but precedence, allowed overrides and dates must be specified and approved.
- Version and timestamp active agreements/rates. Store calculation inputs, snapshot of applied rate/policy and reason, not just a mutable pointer.
- Employee with receptionist and teacher positions can carry separate dated agreements, contributing to one tenant payroll without duplicate time counting.

## Decisions Requiring Explicit Review
- Whether quota resets monthly, crossing which dates/time zone; treatment for partial months and start/end employment.
- Which sessions count toward quota and what happens on canceled or substitute sessions.
- How to select excess sessions (chronological default proposed, not preapproved); partial hours, ties, refunds, negative adjustments.
- Whether excess teaching compensation differs from legally defined overtime. Keep `EXCESS_TEACHING_PAY` distinct from `LEGAL_OVERTIME_PAY` and request legally vetted rules before enabling the latter.
- Which policy governs if employee works across centers in same period and the fixed salary/quota belongs to a cross-center assignment.

## Tests
Existing teaching-rate regression for class type/student count; different center override; mid-period rate change; session/hour quota; under quota reasons; excess selection reproducibility; cross-center assignment; rounding and decimal precision; finalized period protection.

## Phase-Specific Review Gates
**Plan gate:** Propose precedence and complete formula-by-example matrix; identify legal/business questions and obtain answers. **STOP for user approval.**
**Implementation gate:** Show calculation trace for representative examples and regression results; **STOP for user acceptance.**
