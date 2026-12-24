# 11 — Implementation status (final, 2026-12-24)

Branch `feature/approval-management-v1` exists in Core.Platform, Identity.Auth and timesheet-management. Nothing is committed, deployed or enabled. The worktrees also hold unrelated uncommitted user changes (audit work); they were preserved. Every mode stays Off until an operator enables it.

## Result

| Repo | Check | Result |
|---|---|---|
| Core.Platform | `dotnet build Core.Platform.sln` | 0 errors |
| Core.Platform | `dotnet test Tests/TimeSheetManagement.Tests` | 423 pass, 0 fail, 5 skip (MySQL-only tests) |
| Identity.Auth | `./mvnw test` | 200 pass, 0 fail, 12 skip (catalog copy refreshed with `TIMESHEET.SUBMIT_ON_BEHALF`) |
| timesheet-management | `npx tsc --noEmit`, `npx eslint` (touched folders), `npm test`, `npm run build` | clean; 142 tests pass (baseline 105); build succeeds |

## Done

- **Auth** directory filter (`?roles=&orgUnitId=`).
- **Gate B** approval engine (module, 9 tables, `AddApproval`, deploy and rollback SQL, `APPROVAL.*`, resolver, runtime, API, tests).
- **Gate C** (Core):
  - Migration `20261224080621_AddApprovalShadowRuns` (+ deploy SQL, schema reference, rollback script, boundary owner); `EveryApprovalTableIsPartOfTheModel` now expects 10.
  - Timesheet adapter: `TimesheetMonthApprovalProcess` (`TIMESHEET.MONTH_APPROVAL`), `TimesheetApprovalUnits` (D16, session revision), `TimesheetMonthFinalizer` (behavior-preserving extraction, used only by the legacy Finalize handler and the adapter), `TimesheetMonthApprovalAdapter`; `Timesheet.csproj` references Approval.
  - Submit handler: Off = legacy, Shadow = legacy + one `ApprovalShadowRuns` row, Enforce = `StartAsync` and no `TIMESHEET_SUBMITTED` broadcast. New command, validator and endpoint `POST api/TimesheetClosing/submit-on-behalf` (`TIMESHEET.SUBMIT_ON_BEHALF`, unit-scopable, not high-risk, D4).
  - Finalize refused (409) while a request is active (D7); Reopen cancels the active request or invalidates an approved one.
  - Payroll B2: `IPayrollTimesheetSource.GetApprovalHoldsAsync` (default empty), `ApprovePayroll` skip reason `ApprovalInProgress`, `PayrollReportRowDTO.ApprovalHeld`, `CanApprove=false` for held rows. `GetClosingStatusesAsync` is unchanged.
  - Additive `MonthStatusDto.Approval`.
  - Catalog JSON exported to both copies.
- **Gate D** (UI): inbox, detail drawer, `DefinitionsTab`, `DefinitionEditor`, `LevelEditorCard`, `ResolvedApproversPreview`, `ProcessModePanel`, `ApprovalMonitor`, `pages/ApprovalsPage.tsx`, route `/approvals`, menu group "Phê duyệt", `routeModules`, notification allow-list (+ test), `NEVER_CACHE` `/Approval`, page guide `approvals`, approval progress in `MonthClosingBanner`, "Gửi thay" in `MonthClosingAdminModal`, tag "Đang trong luồng duyệt" in `PayrollReportPage`.

## Tests added (main cases only, per the new rule in CLAUDE.md)

`Approval/TimesheetMonthApprovalTests` (legacy finalize unchanged; finalize refused while a request is active), `Payroll/TimesheetApprovalPayrollHoldTests` (held month skipped with the reason, report shows `ApprovalHeld`, `CanApprove=false`), `closingProgress.test.ts`. Existing protected suites are unchanged and green.

## Not covered by new tests (decision: main cases only)

The doc 07 matrix items for the Timesheet adapter beyond the above (on-behalf scope checks, Shadow-writes-only-ShadowRuns, adapter apply/reject, T55 finalizer-reference architecture test, every payroll report state) were not written. Add them before a pilot if the review wants them.

## Unverified (keep production rollout blocked)

No MySQL or Docker here. Unverified: `ApprovalMySqlConstraintTests`, `SchemaReconciliationTests` against a real database, `HighRiskRollbackTests`, the deploy and rollback SQL, the schema reference (parsed from SQL, not a live database), and replacing a draft's levels (unique index order).

- The deploy SQL `20261224080621_AddApprovalShadowRuns.sql` was written by hand in the generator's format because `dotnet ef migrations script` could not build while a Visual Studio debug session locked the host DLL. Regenerate it with the command in its header and diff before use.
- The new Timesheet paths (Enforce submit, on-behalf, approve to finalize) are covered only by the engine's own tests and the two small tests above, not by an end-to-end run.

## Gate B deviations to remember

Definitions and settings need a registered process (now registered by Timesheet); `PublishedVersionId` has no FK; reject-back only on `ApplyFailed`; a throwing adapter `HandleApprovedAsync` fails the whole request, so adapters refuse through `ValidateBeforeCompletionAsync`; Enforce needs `EnabledFromYear/Month`.

## Gate C notes

- Existing handler constructors keep their signatures: the approval services are optional trailing parameters (`null` = flow off), so the protected closing tests compile unchanged.
- `TimesheetMonthFinalizer` is public (DI needs a public constructor) but has no endpoint or MediatR request.
- The on-behalf button shows for holders of `TIMESHEET.SUBMIT_ON_BEHALF` on a locked month; the server answers 409 while the flow is not enforced.
- Proxy reasons are the codes `UNAVAILABLE` and `OTHER` (the process contract); the UI labels them.

## Next (human)

1. Run the MySQL-backed tests and the deploy/rollback SQL on a copy of the database.
2. Pilot (Gate E): create a role for center managers, publish a definition, set Shadow, compare `ApprovalShadowRuns`, then Enforce for one center and month.
