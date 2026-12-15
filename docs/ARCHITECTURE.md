# Architecture

YGrab downloads albums and tracks from YouTube Music as tagged audio, or one YouTube video. Project boundaries: [ADR 1](adr/0001-project-layout-and-enforced-rules.md).

## Call flow

```mermaid
flowchart LR
    clients(["Browser, ygrab CLI"])
    subgraph server["YGrab.Server"]
        api["Api"]
        workers["Workers"]
        features["Features"]
        integrations["Integrations"]
    end
    db[("SQLite")]
    clients -->|"HTTP"| api
    api -->|"server-sent events"| clients
    api --> features
    workers --> features
    features --> integrations
    features --> db
```

## Jobs

`Job` is an immutable state machine in `YGrab.Domain`. `JobRegistry` keeps every job in memory. An endpoint starts, retries, moves or removes a job and returns without waiting for a download.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Queued
    Queued --> Running
    state Running {
        direction LR
        Resolving --> Downloading
        Downloading --> Packaging
    }
    Running --> Waiting: transient error
    Waiting --> Running: retry time
    Running --> Queued: rate limit
    Running --> Finished
    state Finished {
        direction LR
        Ready --> Expired: retention
        Incomplete --> Expired: retention
        Failed
        Skipped
    }
    Finished --> Queued: retry
```

`Running` groups the three active states. Only `Failed` and `Incomplete` jobs can be retried. A restart puts each running job back in `Queued`. Removing a job cancels its step and deletes its files.

Three workers drive the jobs:

- `JobStartup` restores the jobs and the cooldown from SQLite before the other workers start.
- `JobRuns` calls `AdvanceJobs` in a loop. Each call runs at most one step of one job, then returns how long to wait. A new or retried job wakes the loop through `JobSignal`.
- `JobSweeper` expires finished jobs past their retention and deletes their files.

An album job runs `Resolve`, one `DownloadTrack` per track, then `Package`. `Resolve` reads the release from YouTube Music and skips the job when another job already covers the release. `Package` fetches the cover, the Deezer tags and the LRCLIB lyrics, then tags the tracks and writes the download. A video job runs `DownloadVideo`, then `Package`. A file that is complete on disk is never downloaded again.

## Persistence

`SqliteWriter` saves each job and the cooldown as one row, on one connection, in one transaction per write. Download progress stays in memory. On restart, `JobStartup` puts each job that a stopped process interrupted back in the queue. The host stops the workers before `SqliteWriter`, so the last saves still commit.

## Events

Every change to `JobRegistry` or `CooldownHolder` goes to `ChangeFeed`. `GET /api/events` sends a snapshot of the jobs and the cooldown, then one `job`, `job-removed` or `cooldown` event per change, in order. A subscriber that falls `ChangeFeed.SUBSCRIBER_CAPACITY` changes behind loses its subscription.

## Rate limits

Every YouTube request comes from the server address. Change a limit only in response to YouTube's behavior. Docs name the constant, never its value.

- `JobRuns` is the only caller of `AdvanceJobs`, so YouTube sees one request at a time, with a random pause from `Pacing` after each step.
- An adapter classifies each YouTube error as `RemoteFailure.RateLimited`, `Transient` or `Unavailable`. The Domain decides what follows.
- A transient error delays the job with `Backoff`, at most `Backoff.MAX_ATTEMPTS` times.
- A rate limit queues the job again and starts the global `Cooldown`. Each strike doubles the pause up to `Cooldown.Cap`. `DELETE /api/cooldown` ends the pause and keeps the strikes. Only a packaged job clears them.
- `YtDlpRunner` passes its own sleep and retry arguments to yt-dlp.
- Covers, Deezer and LRCLIB retry transient errors, except a 429 answer. LRCLIB lookups run one at a time with `LyricsPause` between them. A failure there never starts the cooldown.

## Telemetry

Spans come from the `ActivitySource` named `YGrab`: one per handler call, job step, `ytmusicapi` call and `yt-dlp` run. `JobMetrics` creates the `YGrab` meter. A job id goes on spans only, never on metrics. The server exports traces, metrics and logs over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. `GET /api/logs` streams the recent log lines from `LogBuffer`.
