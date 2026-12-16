# Instructions for AI coding agents

Before changing code in this repository, read and follow [docs/ai/development-guide.md](docs/ai/development-guide.md). It is the single source of rules for architecture, module boundaries, authorization, database work and coding conventions.

Quick facts: modular monolith on .NET 8, ASP.NET Core, MediatR, EF Core + MySQL. Validate every change with `dotnet build Core.Platform.sln` and `dotnet test Tests/TimeSheetManagement.Tests`. Never read row data of real databases or commit secrets or data dumps.

Human-facing Vietnamese documentation is in [docs/](docs/README.md). When a rule or the structure changes, update both the Vietnamese docs and the English guide in the same change.
