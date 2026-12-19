# 1. Server project boundaries

Status: proposed

## Context

HTTP endpoints and background workers call the same handlers. A project per server layer adds project references, `InternalsVisibleTo` entries and build time, for boundaries that namespaces and [ArchUnitNET](https://archunitnet.readthedocs.io/) tests can check.

The CLI publishes as a native executable and reads the same HTTP records as the server. A copy of those records can drift without a build error. A reference to the server pulls ASP.NET Core, SQLite and Python into the executable.

## Decision

Keep four projects. Use namespaces for boundaries inside the server.

| Project           | Why a separate project?                                                                                                                         |
| ----------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- |
| `YGrab.Domain`    | The compiler and analyzers can reject I/O and dependencies on the server.                                                                       |
| `YGrab.Contracts` | The CLI and the server share the HTTP records and the JSON serializer context without referencing each other.                                   |
| `YGrab.Cli`       | `ygrab` publishes as a native executable without ASP.NET Core, SQLite or Python.                                                                |
| `YGrab.Server`    | HTTP endpoints and workers call the same handlers. CSnakes generates the Python bindings in this project, so shared interfaces need no project. |

Inside `YGrab.Server`, dependencies go `Api` → `Features` ← `Infrastructure`. `Program` registers `Infrastructure`. `Configuration` is shared. Two `Features` modules never depend on each other in a cycle.

## Adding a use case

Follow [`RetryJob`](../../apps/server/src/YGrab.Server/Features/Jobs/RetryJob/). A slice declares `<Slice>Command` in `Command.cs` or `<Slice>Query` in `Query.cs`. Keep each slice independent. Move shared logic to the module root.

Put HTTP endpoints under `Api/Modules` and shared HTTP code under `Api/Common`. Register services in the module's `DependencyInjection.cs`. Endpoints and workers send commands and queries through the `ISender` of [Mediator](https://github.com/martinothamar/Mediator), which runs `HandlerBehavior` around each handler. Its source generator registers each handler as a singleton.

## Enforcement

`CheckLayerBans` fails the build if a project under `src` lacks `eng/BannedSymbols.<Project>.txt`. The [banned API analyzer](https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.BannedApiAnalyzers/BannedApiAnalyzers.Help.md) reports banned APIs as `RS0030`.

Tests check [dependencies](../../apps/server/tests/YGrab.ArchitectureTests/LayerTests.cs), [slices](../../apps/server/tests/YGrab.ArchitectureTests/SliceTests.cs), [naming](../../apps/server/tests/YGrab.ArchitectureTests/NamingTests.cs) and [domain invariants](../../apps/server/tests/YGrab.ArchitectureTests/DomainTests.cs).

## Consequences

- Inside `YGrab.Server`, a forbidden dependency fails a test, not the build.
- A new module needs a folder and a `DependencyInjection.cs`, not a project.
- No test checks the `Api` layout or the `DependencyInjection.cs` convention. A misplaced endpoint still builds.
- Handlers are internal, so `YGrab.Tests` needs `InternalsVisibleTo`.
