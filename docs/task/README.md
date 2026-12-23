# Education Center HR Extension — Claude Code Master Instructions

## Context / Confirmed Decisions
- The application already isolates data by **tenant**. Preserve this implementation; do not redesign tenant isolation.
- The target is **shared employees within a tenant, center-scoped operations and permissions** (Model B).
- A person may work at multiple centers and in multiple positions, including teacher and receptionist.
- Existing **teaching schedules**, automatic teacher-attendance creation, manager attendance review/finalization, and **per-session teaching-rate engine** must remain intact.
- Teaching rates already depend on **class type and student count**; reuse them, do not replace with a flat rate.
- Centers must be able to configure under-quota treatment and excess-teaching compensation. Allow tenant defaults and controlled employee overrides where appropriate.
- Requirements describe the desired behavior, not assumed source-code/database facts. Inspect the repository and adapt to what actually exists.

## Required Reading Order
1. `01-center-rbac.md`
2. `02-employee-work-schedule.md`
3. `03-unified-attendance.md`
4. `04-compensation-policy.md`
5. `05-payroll-management.md`
6. `06-contract-management.md`

## STOP-AND-REVIEW PROTOCOL (MANDATORY)
**Never continue through a gate without explicit user approval in the current conversation. Silence is NOT approval.** These rules override any instruction in the task documents to implement changes.

### Gate 0 — Repository discovery (read-only)
- Inspect existing architecture, modules, data ownership, RBAC, schema/migrations, API/frontend, tests, jobs and integrations.
- Produce `docs/plans/00-current-state-and-roadmap.md` with factual findings (reference exact paths), gaps, risks, data strategy, dependency order and open business questions.
- **STOP. Ask the user to review and explicitly approve the roadmap. Do not modify source, schema, or runtime configuration.** Only write the requested review document.

### For EACH of the six phases, apply both gates
**Gate P (Plan review):** After the previous phase is approved (or before phase 1, after Gate 0), create `docs/plans/0X-<phase>-plan.md` covering requirements, current-code touchpoints, schema changes and backfill, center authorization, API/UI, edge cases, tests, migration rollback, acceptance criteria, and unresolved decisions. **STOP. Wait for explicit approval of that phase's plan before touching implementation.**

**Gate I (Implementation review):** Implement **only the explicitly approved phase** and its dependencies within the approved scope. Run available tests; report files changed, migration and rollback details, behavior verified, failures, and screenshots/manual QA steps if relevant. **STOP. Wait for explicit user acceptance before starting the next phase.**

If the approved plan needs a material alteration, sensitive destructive migration, or ambiguous business-policy decision: **STOP immediately**, explain options and request approval again. Do not infer policy.

### Approval language
Proceed only when user explicitly says something equivalent to **“Approve Gate 0”, “Approve Phase N plan”,** or **“Accept Phase N implementation; proceed to the next plan”**. An approval of *one gate* never approves future gates. Do not use autonomous mode to skip reviews.

## Cross-Cutting Invariants
1. Tenant boundary enforced on every query, mutation, async job, and export; center membership cannot cross tenants.
2. Center-level operations are backend-authorized. Distinguish job **position** from access-control **role**.
3. One tenant-level employee identity can have multiple center/position assignments with effective dates; avoid duplicate people.
4. Teaching and work scheduling remain separate domains; feed a unified attendance workflow.
5. Prevent duplicate generation, track source identity, handle overlapping intervals without assuming which pay is owed.
6. Finalized attendance/payroll is immutable without an explicit auditable correction process.
7. Monetary calculations use decimal arithmetic, versioned rules, effective dates, and snapshots; never overwrite historical calculations by changing configuration.
8. Protect existing teaching-rate rules based on class type and enrolled student count; preserve existing semantics of student-count snapshot and eligible sessions until clarified in repo.
9. Support tenant defaults, center-level policy and employee/assignment agreement overrides only after specifying precedence and effective dates.
10. No destructive migration or global permission change without explicit approval and rollback/backfill plan.

## Suggested Phase Order
1. Center-scoped RBAC and shared employee assignments.
2. Employee work scheduling.
3. Unified attendance.
4. Compensation policies and teaching quotas.
5. Payroll calculation and finalization.
6. Contract lifecycle/document management.

## Define Done per Phase
- Approved plan implemented, relevant migration safe, automated and authorization tests run, existing teacher regression tests pass, documentation updated, no unresolved blocker silently bypassed.

## Starter message for Claude Code
Read `docs/tasks/README.md` and all six numbered requirement files. Start **Gate 0 only**: inspect this repository and create `docs/plans/00-current-state-and-roadmap.md`. Summarize the findings and **STOP for my review**. Do not change product code or schema and do not proceed to a phase plan until I explicitly approve Gate 0.
