# Claude Code Guide

Core.Platform: business API, modular monolith on .NET 8, ASP.NET Core, MediatR, EF Core + MySQL.

The full rules for this repository are in the development guide below (imported, so it is always loaded). Follow it for every change. Human-facing Vietnamese docs live in `docs/`; keep both in sync when rules or structure change.

@docs/ai/development-guide.md

## Working rules

- Inspect the worktree before editing and preserve existing user changes; make focused changes.
- Run `dotnet build Core.Platform.sln` and `dotnet test Tests/TimeSheetManagement.Tests` before finishing.
- Never read or print row data of real databases, and never print secrets from configuration; structure only.
- Do not add credentials, real data, build output (`bin/`, `obj/`) or `.vs/` to Git.
- Tests: write only unit tests for the main cases (the normal path and the one or two rules that matter most). Do not add exhaustive edge-case, permutation or duplicate tests unless the user asks.
