---
name: mutation-testing
description: Load before you run Stryker.NET (mise run test:mutation, dotnet-stryker), read its report, or add a test or a deletion because of a surviving mutant.
---

# Mutation testing

Stryker.NET mutates every project of `apps/server/YGrab.slnx` and runs `YGrab.Tests` against each mutant. The goal is to find logic that no test checks. The mutation score is not a target and has no threshold.

## Run

- A run is CPU heavy. Ask the user before starting one.
- `mise run test:mutation` mutates the whole solution with 8 workers.
- `mise run test:mutation --since:master` tests only the mutants in code changed since `master`. Use it for a change. Run the whole solution only now and then, and expect equivalent mutants in old code.
- `mise run test:mutation --mutate "**/YGrab.Domain/Cooldown.cs"` scopes the run to a file or a folder. The glob matches the path from the project folder name.
- The task writes `artifacts/mutation/reports/mutation-report.{html,json}`. Add `--log-to-file` to get the logs in `artifacts/mutation/logs`.
- Never build the solution during a run. Stryker uses the same `bin` folders.

## Read the report

List the survivors with their line and replacement:

```bash
jq -r '.files | to_entries[] | (.key | split("/") | last) as $f | .value.mutants[]
  | select(.status == "Survived" and .static == false)
  | "\($f):\(.location.start.line) \(.mutatorName) -> \(.replacement)"' \
  artifacts/mutation/reports/mutation-report.json
```

The query skips static mutants. A mutant in a static initializer is never active, because the type is already loaded. It survives even when a test covers it.

Ignore `NoCoverage`. The tests never call the Python catalog or a real yt-dlp, so part of the code around them has no coverage.

`CompileError` mutants come from Stryker safe mode, which drops every mutant of a method when one of them does not compile. Ignore them.

## Triage each survivor

Read the mutated line and classify the survivor before you write anything:

1. Missing assertion: the mutant breaks behavior that a user or a caller can observe. Add or extend a test that asserts that behavior through the public API of the type. Never assert the mutated expression or a private detail.
2. Code that does nothing: removing the statement or forcing the condition changes nothing, because the code is dead or repeats another check. Delete the code instead of testing it.
3. Equivalent mutant: the mutant cannot change behavior (`count > 0` against `count >= 0` when `count` is never 0, a `_logger.IsEnabled` guard, a capacity hint). Leave it. Never add a `// Stryker disable` comment or a line range to `mutate`.

Before you call a mutant equivalent, check whether the code it mutates is needed. An equivalent mutant often points to code you can delete or simplify, which removes the mutant.

Leave these survivors too:

- A changed log or error message. Tests never assert wording.
- A removed argument guard (`ThrowIfNull`, `ThrowIfNegative`, `ThrowIfNotFinite`). No test passes an invalid argument.

Several survivors on one line usually share one cause. Fix the cause once.

## Configuration

- `apps/server/stryker-config.json` holds the settings.
- `test-runner` is `mtp`, because the tests run on xUnit v3 with Microsoft Testing Platform.
- `additional-timeout` is 2000 ms, so a mutant that hangs a test ends as `Timeout` in a few seconds.
- `ignore-methods` skips the arguments of the `[LoggerMessage]` methods (`Log*` and `UseCaseFailed`) and of exception constructors. Add the name of a new `[LoggerMessage]` method that does not start with `Log`.
- `mutate` excludes `DependencyInjection.cs` and the telemetry. Metrics and spans are not worth a test.
- Ask the user before you add a mutator to `ignore-mutations` or a `break` threshold.
