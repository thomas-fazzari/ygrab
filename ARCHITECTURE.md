# Architecture

YGrab downloads albums and tracks from YouTube Music as tagged audio, or one YouTube video.

## Layers

```mermaid
flowchart TB
    browser(["Browser<br/>(SolidJS client)"]) -->|"HTTP"| host["Host<br/>(composition root, endpoints, auth)"]
    cli["CLI"] -->|"HTTP"| host
    cli --> contracts["Contracts<br/>(API DTOs and JSON context)"]
    host --> contracts
    host --> engine["Engine<br/>(use cases, ports, ChangeFeed)"]
    host -.->|"registers only"| infrastructure["Infrastructure<br/>(SQLite, yt-dlp, tags, background services)"]
    host -.->|"registers only"| python["Infrastructure.Python<br/>(ytmusicapi through CSnakes)"]
    infrastructure --> engine
    python --> engine
    engine --> domain["Domain<br/>(Job state machine, value objects, policies)"]
```

The edges are enforced by the `apps/server/eng/BannedSymbols.*.txt` files and architecture tests.

Domain is pure: no I/O, time or randomness. The Cli never touches the Engine or SQLite: the job runner and the SQLite writer live in the Host.

## Conventions

- A use case is a static class `<Feature>` in the file `<Feature>Handler.cs`, under `Engine/Features/`. It nests its public `<Feature>Request` record, which implements `ICommand<TOutcome>` or `IQuery<TResult>`, its internal `Handler`, which implements `IRequestHandler<TRequest, TResponse>`, and a public `union <Feature>Outcome`. A handler that returns a shared type (`Done`, `Cooldown`, `Status`) has no outcome union. There is no mediator.
- `Engine/Features/` groups the use cases by area (`Jobs`, `Processing`, `Cooldown`, `Diagnostics`), next to the services that several of them share, such as `JobRegistry`. A `Ports/` folder in each area holds the port interfaces that the area uses. `Engine/Cqrs/` holds the handler contracts, the shared outcomes and the decorator.
- A failure case derives from `Failure`. `Invalid`, `NotFound` and `AlreadyGrabbed` are shared. A case that only one use case reports is nested in its static class (`RetryJob.NotRetryable` for example).
- A use case never references the nested types of another use case. Logic that two use cases need goes to an internal service (`JobRemoval` for example). An architecture test enforces this.
- A validation failure carries a stable code such as `music_link.invalid`, never a message. The Host maps the code to the text of the answer.
- One decorator wraps every handler. It traces the call when a listener is attached, and it logs each `Failure` outcome at the debug level.
- The Domain owns every policy. An adapter only translates I/O and classifies errors into a `RemoteFailure`.
- A limit, a timeout or a pause is a named constant. Docs name the constant, never its value.

## Jobs

`Job` is an immutable state machine. Jobs live in memory and are saved to SQLite on each transition, so a restart resumes them. A file that is complete on disk is never downloaded again.

## Rate limits

Every request comes from the VPS address, and a flagged address stays flagged. One job runs one step at a time, with a pause after each request, a backoff on transient errors and a global cooldown on rate limits. Change these values only for a reason that comes from YouTube's behavior.

The lyrics lookups at LRCLIB run one request at a time, with the pause `LyricsPause` between two requests. An unreachable or overloaded LRCLIB stops the lookups of the job. The lookups never touch the YouTube cooldown.

## Telemetry

The Engine and the adapters emit spans and metrics through the BCL `ActivitySource` and `Meter` named `YGrab`, so no layer below the Host references OpenTelemetry. The Host exports them over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. A job id goes on spans only, never on metrics.
