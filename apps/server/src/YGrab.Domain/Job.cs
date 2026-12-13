// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

/// <summary>
/// One request to grab, as an immutable state machine.
/// </summary>
/// <remarks>
/// A transition that does not fit the current state throws <see cref="InvalidOperationException"/>.
/// <see cref="Progress"/>, <see cref="Requeue"/>, <see cref="Abort"/> and <see cref="Expire"/>
/// return the job unchanged instead.
/// </remarks>
public sealed record Job
{
    internal const string REFUSED_MESSAGE = "YouTube refuses the downloads: check yt-dlp";
    internal const string NOTHING_DOWNLOADED_MESSAGE = "No track could be downloaded";

    private Job() { }

    public JobId Id { get; private init; }

    public Uri Url { get; private init; } = null!;

    public JobWork Work { get; private init; } = null!;

    public JobRequest Request =>
        Work switch
        {
            JobWork.Audio audio => audio.Request,
            JobWork.Video video => video.Request,
        };

    public bool Force { get; private init; }

    public DateTimeOffset CreatedAt { get; private init; }

    public double QueueRank { get; private init; }

    public JobState State { get; private init; } = null!;

    /// <summary>
    /// The failed tries of the current step (the resolve or the current track).
    /// </summary>
    public int Attempt { get; private init; }

    /// <summary>
    /// The progress from 0 to 100. It is not stored.
    /// </summary>
    public int Percent { get; private init; }

    public bool IsActive =>
        State
            is JobState.Resolving
                or JobState.Downloading
                or JobState.Waiting
                or JobState.Packaging;

    public bool CanRetry => State is JobState.Failed or JobState.Incomplete;

    public bool IsLive => State is JobState.WithFile or not JobState.Finished;

    public bool CanMove => State is JobState.Queued;

    public bool CanFallBackToVideo =>
        State is JobState.Failed
        && Work is JobWork.Audio { Resolved: null, Request.Link: TrackLink };

    public bool IsFinished => State is JobState.Finished;

    public DateTimeOffset? FinishedAt => (State as JobState.Finished)?.FinishedAt;

    public DateTimeOffset? RetryAt => (State as JobState.Waiting)?.RetryAt;

    public static Job Create(
        JobId id,
        Uri url,
        JobRequest request,
        bool force,
        double queueRank,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(request);
        ThrowIfNotFinite(queueRank);

        return new Job
        {
            Id = id,
            Url = url,
            Work = JobWork.Start(request),
            Force = force,
            CreatedAt = now,
            QueueRank = queueRank,
            State = new JobState.Queued(),
        };
    }

    /// <exception cref="InvalidOperationException">The stored fields break an invariant.</exception>
    public static Job Restore(
        JobId id,
        Uri url,
        JobWork work,
        bool force,
        DateTimeOffset createdAt,
        double queueRank,
        JobState state,
        int attempt
    )
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(state);

        var job = new Job
        {
            Id = id,
            Url = url,
            Work = work,
            Force = force,
            CreatedAt = createdAt,
            QueueRank = queueRank,
            State = state,
            Attempt = attempt,
            Percent = work.PercentAt(0),
        };
        var problem = job switch
        {
            { Attempt: < 0 } => "its attempt is negative",
            { QueueRank: var rank } when !double.IsFinite(rank) => "its queue rank is not finite",
            {
                State: not (JobState.WithFile or JobState.Expired),
                Work: JobWork.Audio { EnrichmentFailure: not null },
            } => $"a {state.GetType().Name} job has an enrichment failure",
            {
                State: JobState.Downloading or JobState.Packaging or JobState.WithFile,
                Work: JobWork.Audio { Resolved: null },
            } => $"a {state.GetType().Name} job has no release",
            {
                State: JobState.Resolving or JobState.Incomplete or JobState.Skipped,
                Work: JobWork.Video,
            } => $"a video job cannot be {state.GetType().Name}",
            { State: JobState.Packaging or JobState.Ready, Work: JobWork.Video { Kept: null } } =>
                $"a {state.GetType().Name} video job has no kept video",
            _ => null,
        };
        return problem is null
            ? job
            : throw new InvalidOperationException($"The stored job {id} is broken: {problem}.");
    }

    /// <summary>
    /// Whether this job already grabs or holds what the request points to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only a queued, active, ready or incomplete job covers a request.
    /// </para>
    /// <para>
    /// A video job covers a video request with the same video id and quality. An audio job covers
    /// only audio requests:
    /// </para>
    /// <list type="bullet">
    /// <item><description>A track job covers its own link and the link of its resolved track.</description></item>
    /// <item><description>An album or album playlist job covers its own link.</description></item>
    /// <item><description>A resolved album or album playlist job covers the link of its album and of a track that it holds.</description></item>
    /// </list>
    /// <para>
    /// A missing track is not held. The resolved track of a track job can have another video id
    /// than its link, since a link to a music video resolves to its audio counterpart.
    /// </para>
    /// </remarks>
    public bool Covers(JobRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return IsLive
            && (Work, request) switch
            {
                (JobWork.Audio audio, JobRequest.Audio { Link: var link }) => audio.Covers(link),
                (JobWork.Video { Request: var mine }, JobRequest.Video other) => mine == other,
                _ => false,
            };
    }

    /// <summary>
    /// Whether this job already grabs or holds everything that a resolved job grabs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only a queued, active, ready or incomplete job covers another job.
    /// </para>
    /// <list type="bullet">
    /// <item><description>A track job covers a track job that holds the same video id.</description></item>
    /// <item><description>A track job never covers an album or album playlist job.</description></item>
    /// <item><description>An album or album playlist job covers a job of the same album, or a track job whose track it holds.</description></item>
    /// </list>
    /// <para>
    /// The held video id is the one of the resolved track, which can differ from the id of the link.
    /// </para>
    /// </remarks>
    /// <param name="resolved">A job that has its release.</param>
    public bool Covers(Job resolved)
    {
        ArgumentNullException.ThrowIfNull(resolved);

        return IsLive
            && Work is JobWork.Audio audio
            && resolved.Work is JobWork.Audio other
            && audio.Covers(other);
    }

    public Job Resume(DateTimeOffset now)
    {
        var due = State switch
        {
            JobState.Queued => true,
            JobState.Waiting waiting => waiting.RetryAt <= now,
            _ => false,
        };
        return !due
            ? throw Wrong(nameof(Resume))
            : (
                this with
                {
                    State = Work is JobWork.Audio { Resolved: null }
                        ? new JobState.Resolving()
                        : new JobState.Downloading(),
                }
            );
    }

    /// <exception cref="InvalidOperationException">The job is neither resolving nor downloading.</exception>
    public JobStep NextStep() =>
        (State, Work) switch
        {
            (JobState.Resolving, JobWork.Audio audio) => new JobStep.Resolve(audio.Request.Link),
            (JobState.Downloading, JobWork.Video { Kept: null } video) => new JobStep.DownloadVideo(
                video.Request
            ),
            (JobState.Downloading, JobWork.Video { Kept: { } kept } video) =>
                new JobStep.Package.Video(video.Request, kept),
            (JobState.Downloading, JobWork.Audio { Resolved.NextTrack: { } track }) =>
                new JobStep.DownloadTrack(track),
            (JobState.Downloading, JobWork.Audio { Resolved: { } resolved } audio) =>
                new JobStep.Package.Audio(audio.Request, resolved),
            _ => throw Wrong(nameof(NextStep)),
        };

    public Job Resolve(Release release)
    {
        ArgumentNullException.ThrowIfNull(release);

        return State is not JobState.Resolving || Work is not JobWork.Audio audio
            ? throw Wrong(nameof(Resolve))
            : (
                this with
                {
                    State = new JobState.Downloading(),
                    Work = audio with { Resolved = JobRelease.Start(release) },
                    Attempt = 0,
                    Percent = 0,
                }
            );
    }

    public Job Skip(JobId duplicateOf, DateTimeOffset now) =>
        State is JobState.Resolving
            ? this with
            {
                State = new JobState.Skipped(duplicateOf, now),
            }
            : throw Wrong(nameof(Skip));

    public Job Progress(double fraction)
    {
        if (State is not JobState.Downloading || !double.IsFinite(fraction))
            return this;

        var percent = Math.Max(Percent, Work.PercentAt(Math.Clamp(fraction, 0, 1)));
        return percent == Percent ? this : this with { Percent = percent };
    }

    public Job CompleteVideo(VideoInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);

        return State is not JobState.Downloading || Work is not JobWork.Video { Kept: null } video
            ? throw Wrong(nameof(CompleteVideo))
            : this with
            {
                Work = video with { Kept = info },
                Attempt = 0,
                Percent = JobRelease.FINISHED_PERCENT,
            };
    }

    public Job CompleteTrack()
    {
        if (
            State is not JobState.Downloading
            || Work is not JobWork.Audio { Resolved: { } resolved } audio
            || resolved.NextIndex() is not (>= 0 and var index)
        )
        {
            throw Wrong(nameof(CompleteTrack));
        }

        var tracked = resolved.Mark(index, TrackState.Done, error: null);
        return this with
        {
            Work = audio with { Resolved = tracked },
            Attempt = 0,
            Percent = Math.Max(Percent, tracked.PercentAt(0)),
        };
    }

    public Job Fail(RemoteFailure failure, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return State is not (JobState.Resolving or JobState.Downloading)
            ? throw Wrong(nameof(Fail))
            : failure switch
            {
                RemoteFailure.RateLimited => this with { State = new JobState.Queued() },
                RemoteFailure.Transient when Attempt + 1 < Backoff.MAX_ATTEMPTS => this with
                {
                    State = new JobState.Waiting(now + Backoff.Delay(Attempt), failure.Reason),
                    Attempt = Attempt + 1,
                },
                RemoteFailure.Transient => GiveUp(failure.Reason, now, refused: true),
                RemoteFailure.Unavailable => GiveUp(failure.Reason, now, refused: false),
            };
    }

    public Job StartPackaging(DateTimeOffset now)
    {
        if (State is not JobState.Downloading || NextStep() is not JobStep.Package package)
            throw Wrong(nameof(StartPackaging));

        return
            package is JobStep.Package.Audio { Resolved: var resolved }
            && resolved.Tracks.All(track => track.IsMissing)
            ? Failed(NOTHING_DOWNLOADED_MESSAGE, now)
            : this with
            {
                State = new JobState.Packaging(),
            };
    }

    /// <param name="enrichmentFailure">Null when the files have the provider tags or the job gets none.</param>
    public Job Finish(
        string fileName,
        long fileSize,
        EnrichmentFailure? enrichmentFailure,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentOutOfRangeException.ThrowIfNegative(fileSize);

        if (
            State is not JobState.Packaging
            || (Work is JobWork.Video && enrichmentFailure is not null)
        )
        {
            throw Wrong(nameof(Finish));
        }

        return this with
        {
            State =
                Work is JobWork.Audio { Resolved.Tracks: var tracks }
                && tracks.Any(track => track.IsMissing)
                    ? new JobState.Incomplete(fileName, fileSize, now)
                    : new JobState.Ready(fileName, fileSize, now),
            Work = Work is JobWork.Audio audio
                ? audio with
                {
                    EnrichmentFailure = enrichmentFailure,
                }
                : Work,
            Percent = JobRelease.FINISHED_PERCENT,
        };
    }

    public Job MoveTo(double queueRank)
    {
        ThrowIfNotFinite(queueRank);

        return CanMove ? this with { QueueRank = queueRank } : throw Wrong(nameof(MoveTo));
    }

    public Job Requeue() =>
        State is JobState.Resolving or JobState.Downloading or JobState.Packaging
            ? this with
            {
                State = new JobState.Queued(),
            }
            : this;

    public Job Abort(string reason, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reason);

        return IsFinished ? this : Failed(reason, now);
    }

    public Job Expire() =>
        State is JobState.WithFile withFile
            ? this with
            {
                State = new JobState.Expired(withFile.FinishedAt),
            }
            : this;

    /// <summary>
    /// Queues the job again with the work that its files do not hold.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Any state but failed or incomplete throws, so the caller checks <see cref="CanRetry"/> first.
    /// </para>
    /// <para>
    /// Missing and refused tracks go back to pending, and so do done tracks whose file is gone. A
    /// video job drops its kept video when the file is gone.
    /// </para>
    /// </remarks>
    /// <param name="gone">The video ids whose file is gone. The caller supplies them since the domain does no I/O.</param>
    public Job Retry(IReadOnlySet<VideoId> gone)
    {
        ArgumentNullException.ThrowIfNull(gone);

        if (!CanRetry)
            throw Wrong(nameof(Retry));

        var work = Work.Retry(gone);
        return this with
        {
            State = new JobState.Queued(),
            Work = work,
            Attempt = 0,
            Percent = work.PercentAt(0),
        };
    }

    // Two refused tracks in a row with no done track mean that YouTube refuses the downloads,
    // so the job fails with REFUSED_MESSAGE.
    private Job GiveUp(string reason, DateTimeOffset now, bool refused)
    {
        if (State is JobState.Resolving || Work is JobWork.Video)
            return Failed(reason, now);

        if (
            Work is not JobWork.Audio { Resolved: { } resolved } audio
            || resolved.NextIndex() is not (>= 0 and var index)
        )
        {
            throw Wrong(nameof(Fail));
        }

        var tracked = resolved.Mark(
            index,
            refused ? TrackState.Refused : TrackState.Missing,
            reason
        );
        var missing = this with
        {
            State = new JobState.Downloading(),
            Work = audio with { Resolved = tracked },
            Attempt = 0,
            Percent = Math.Max(Percent, tracked.PercentAt(0)),
        };
        return refused && RefusedTwice(tracked, index)
            ? missing.Failed(REFUSED_MESSAGE, now)
            : missing;
    }

    private static bool RefusedTwice(JobRelease tracked, int index) =>
        index > 0
        && tracked.Tracks[index - 1].State is TrackState.Refused
        && !tracked.Tracks.Any(track => track.State is TrackState.Done);

    private Job Failed(string reason, DateTimeOffset now) =>
        this with
        {
            State = new JobState.Failed(reason, now),
        };

    private static void ThrowIfNotFinite(double queueRank)
    {
        if (!double.IsFinite(queueRank))
        {
            throw new ArgumentOutOfRangeException(
                nameof(queueRank),
                queueRank,
                "The rank is not finite."
            );
        }
    }

    private InvalidOperationException Wrong(string transition) =>
        new($"{transition} does not apply to job {Id} in state {State.GetType().Name}.");
}
