# Repository Guidelines

## Project Structure & Module Organization

This repository contains the .NET 10 WPF solution for AutoFlow. `开发文档.md` remains the product and architecture source of truth; `CLAUDE.md` defines the contributor workflow.

Use the existing project boundaries: `AutoFlow.App` for WPF UI, `AutoFlow.Core` for contracts and domain logic, `AutoFlow.Windows` for Win32 integration, `AutoFlow.Storage` for local persistence, `AutoFlow.Infrastructure` for platform services, and `AutoFlow.Tests` for MSTest tests. Store designs in `docs/design/`, plans in `docs/plans/`, and current status in `开发进度.md`.

## Build, Test, and Development Commands

Run these commands from the repository root on Windows:

- `dotnet restore` — restore NuGet dependencies.
- `dotnet build AutoFlow.sln` — compile all projects and surface warnings.
- `dotnet test AutoFlow.sln` — run the complete test suite.
- `dotnet run --project AutoFlow.App` — launch the WPF application.
- `dotnet run --project AutoFlow.App -- --input-test` — launch the explicit Win32 input diagnostics.
- `dotnet run --project AutoFlow.App -- --execution-test` — launch the isolated execution-engine diagnostics.
- `dotnet run --project AutoFlow.App -- --editor-test` — launch action-editor diagnostics.
- `dotnet format AutoFlow.sln` — apply configured C# formatting.

## Coding Style & Architecture

Use four-space C# indentation and .NET naming: `PascalCase` for types and public members, `camelCase` for locals and parameters, `_camelCase` for private fields, and `I` for interfaces. Suffix asynchronous methods with `Async`. Keep code-behind minimal and use MVVM bindings.

Maintain the dependency flow `UI -> Core services -> executors -> Windows adapters`. Isolate P/Invoke, hooks, `SendInput`, DPI, and privilege handling inside `AutoFlow.Windows`; core execution logic must remain independently testable.

## Testing Guidelines

Add MSTest 4 tests under `AutoFlow.Tests`, mirroring the production namespace. Prefer names such as `Execute_WhenCancelled_StopsPromptly`. No coverage threshold is configured yet. Prioritize negative monitor coordinates, mixed DPI, modifier-key ordering, cancellation, permission boundaries, recording throughput, and preset compatibility.

## Commits & Pull Requests

Follow the Conventional Commit format specified in `CLAUDE.md`, for example `feat(execution): add pause support` or `docs: clarify recording safety`. Keep commits focused. Pull requests should summarize behavior and architecture impact, link relevant issues or design documents, list verification commands, and include screenshots for UI changes. Call out Windows version, DPI, multi-monitor, or privilege assumptions when relevant.

When the user confirms that a manual test has passed, update `开发进度.md` with the verified behavior and then create one focused Git commit for the completed, tested work. Write Git commit subjects in Chinese while retaining the Conventional Commit prefix, for example `feat(recording): 接入正式录制流程`. Do not commit before the user's confirmation at a manual test gate.

## Security & Agent Workflow

Never persist keystrokes outside an explicit recording session or upload presets, recordings, or logs. Do not commit local configuration, generated logs, screenshots, or secrets. Before feature work, follow `CLAUDE.md`: obtain design approval, write the implementation plan, use test-driven changes, and avoid unrelated refactors.
