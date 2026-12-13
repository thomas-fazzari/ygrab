// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Logging;
using YGrab.Domain;
using YGrab.Engine.Diagnostics;

namespace YGrab.Engine.Jobs;

/// <summary>
/// Runs one step of the current job: resolve, download a track or a video, or package.
/// </summary>
/// <remarks>
/// <para>
/// A video job never resolves, since one download gives the video file and its title.
/// </para>
/// <para>
/// A call runs at most one network step and never waits, except for the pauses of the lyrics
/// source. The outcome tells the caller how long to wait.
/// </para>
/// <para>
/// A rate limit starts the <see cref="Cooldown"/>, and only a packaged job clears it. A ring ends
/// the cooldown wait, so ending the cooldown resumes the jobs.
/// </para>
/// <para>
/// The providers of the extra tags and of the lyrics are not YouTube, so their failures change
/// neither the cooldown nor the retries of the job.
/// </para>
/// <para>
/// Removing a job during its step stops the step and deletes the files that it left.
/// </para>
/// </remarks>
public static partial class AdvanceJobs
{
    private const string REMOVED_STATE = "Removed";

    public sealed record AdvanceJobsRequest : ICommand<AdvanceJobsOutcome>;

    public sealed record Idle;

    /// <param name="NotBefore">The time before which no ring ends the wait.</param>
    public sealed record WaitUntil(DateTimeOffset At, DateTimeOffset NotBefore);

    public sealed record Stepped;

    public readonly union AdvanceJobsOutcome(Idle, WaitUntil, Stepped);

    internal sealed partial class Handler(
        JobRegistry jobs,
        CooldownHolder cooldown,
        ActiveStep activeStep,
        ICatalog catalog,
        IAudioSource audio,
        IVideoSource videos,
        ICoverSource covers,
        IReleaseEnricher enricher,
        ILyricsSource lyricsSource,
        IJobOutput output,
        Random random,
        TimeProvider timeProvider,
        JobMetrics metrics,
        ILogger<Handler> logger
    ) : IRequestHandler<AdvanceJobsRequest, AdvanceJobsOutcome>
    {
        public async ValueTask<AdvanceJobsOutcome> HandleAsync(
            AdvanceJobsRequest request,
            CancellationToken cancellationToken
        )
        {
            var now = timeProvider.GetUtcNow();
            if (cooldown.Current is { Until: { } until } active && active.IsActiveAt(now))
                return new WaitUntil(until, now);

            var job = jobs.Active() ?? jobs.NextQueued();
            if (job is null)
                return new Idle();

            if (job.RetryAt is { } retryAt && retryAt > now)
                return new WaitUntil(retryAt, now);

            // The step exists before the job is read again, so a removal either shows in the read
            // or cancels the step
            using var step = activeStep.Begin(job.Id, cancellationToken);
            if (jobs.Get(job.Id) is not { } registered)
                return new Stepped();

            try
            {
                return await RunAsync(registered, now, step.Token);
            }
            catch (OperationCanceledException)
                when (step.Token.IsCancellationRequested
                    && !cancellationToken.IsCancellationRequested
                )
            {
                return Pause(job: null);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                var aborted = await jobs.UpdateAsync(
                    job.Id,
                    current => current.Abort(exception.Message, timeProvider.GetUtcNow()),
                    CancellationToken.None
                );
                if (aborted is not null)
                    throw;

                LogRemovedStepFailed(job.Id.Value, exception);
                return Pause(job: null);
            }
            finally
            {
                // Files can outlive the removal, since the step wrote them after the delete
                if (jobs.Get(job.Id) is null)
                    output.Delete(job.Id);
            }
        }

        private async ValueTask<AdvanceJobsOutcome> RunAsync(
            Job job,
            DateTimeOffset now,
            CancellationToken cancellationToken
        )
        {
            var current = job.State is JobState.Queued or JobState.Waiting
                ? await jobs.UpdateAsync(job.Id, next => next.Resume(now), cancellationToken)
                : job;
            if (current is null)
                return new Stepped();

            var next = current.NextStep();
            using var run = metrics.StartStep(current.Id, next);
            try
            {
                return next switch
                {
                    JobStep.Resolve step => await ResolveAsync(
                        current,
                        step.Link,
                        run,
                        cancellationToken
                    ),
                    JobStep.DownloadTrack step => await DownloadAsync(
                        current,
                        step.Track,
                        run,
                        cancellationToken
                    ),
                    JobStep.DownloadVideo step => await DownloadVideoAsync(
                        current,
                        step.Video,
                        run,
                        cancellationToken
                    ),
                    JobStep.Package => await PackageAsync(current, cancellationToken),
                };
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                run.Fail(exception.GetType().FullName!);
                throw;
            }
        }

        private async ValueTask<AdvanceJobsOutcome> ResolveAsync(
            Job job,
            MusicLink link,
            JobMetrics.StepRun run,
            CancellationToken cancellationToken
        )
        {
            var lookup = await catalog.FindAsync(link, cancellationToken);
            var now = timeProvider.GetUtcNow();
            return lookup switch
            {
                Release release => Pause(
                    await jobs.UpdateAsync(
                        job.Id,
                        current => ResolveOrSkip(current, release, now),
                        cancellationToken
                    )
                ),
                RemoteFailure failure => await FailAsync(job, failure, run, cancellationToken),
                null => throw Unreachable.NullUnion(),
            };
        }

        private Job ResolveOrSkip(Job job, Release release, DateTimeOffset now)
        {
            var resolved = job.Resolve(release);
            return jobs.FindResolvedCover(resolved) is { } duplicate
                ? job.Skip(duplicate.Id, now)
                : resolved;
        }

        private async ValueTask<AdvanceJobsOutcome> DownloadAsync(
            Job job,
            JobTrack track,
            JobMetrics.StepRun run,
            CancellationToken cancellationToken
        )
        {
            var videoId = track.Track.VideoId;
            if (audio.IsDownloaded(job.Id, videoId))
            {
                await jobs.UpdateAsync(
                    job.Id,
                    current => current.CompleteTrack(),
                    cancellationToken
                );
                return new Stepped();
            }

            var download = await audio.DownloadAsync(
                job.Id,
                videoId,
                fraction => jobs.Update(job.Id, current => current.Progress(fraction)),
                cancellationToken
            );
            return download switch
            {
                Downloaded => Pause(
                    await jobs.UpdateAsync(
                        job.Id,
                        current => current.CompleteTrack(),
                        cancellationToken
                    )
                ),
                RemoteFailure failure => await FailAsync(job, failure, run, cancellationToken),
                null => throw Unreachable.NullUnion(),
            };
        }

        private async ValueTask<AdvanceJobsOutcome> DownloadVideoAsync(
            Job job,
            JobRequest.Video video,
            JobMetrics.StepRun run,
            CancellationToken cancellationToken
        )
        {
            if (videos.FindKept(job.Id, video.VideoId) is { } kept)
            {
                await jobs.UpdateAsync(
                    job.Id,
                    current => current.CompleteVideo(kept),
                    cancellationToken
                );
                return new Stepped();
            }

            var download = await videos.DownloadAsync(
                job.Id,
                video.VideoId,
                video.Quality,
                fraction => jobs.Update(job.Id, current => current.Progress(fraction)),
                cancellationToken
            );
            return download switch
            {
                VideoInfo info => Pause(
                    await jobs.UpdateAsync(
                        job.Id,
                        current => current.CompleteVideo(info),
                        cancellationToken
                    )
                ),
                RemoteFailure failure => await FailAsync(job, failure, run, cancellationToken),
                null => throw Unreachable.NullUnion(),
            };
        }

        private async ValueTask<AdvanceJobsOutcome> PackageAsync(
            Job job,
            CancellationToken cancellationToken
        )
        {
            var now = timeProvider.GetUtcNow();
            var packaging = await jobs.UpdateAsync(
                job.Id,
                current => current.StartPackaging(now),
                cancellationToken
            );
            if (packaging is not { State: JobState.Packaging })
                return new Stepped();

            var (file, enrichmentFailure) = packaging.Request switch
            {
                JobRequest.Video video => (PackageVideo(packaging, video.VideoId), null),
                JobRequest.Audio audio => await PackageAudioAsync(
                    packaging,
                    audio.Link,
                    cancellationToken
                ),
            };
            var finished = timeProvider.GetUtcNow();
            var done = await jobs.UpdateAsync(
                job.Id,
                current => current.Finish(file.Name, file.Size, enrichmentFailure, finished),
                cancellationToken
            );

            await cooldown.UpdateAsync(current => current.Clear());
            return Pause(done);
        }

        private async ValueTask<(
            PackagedFile File,
            EnrichmentFailure? EnrichmentFailure
        )> PackageAudioAsync(Job job, MusicLink link, CancellationToken cancellationToken)
        {
            var release = job.Release
                ?? throw new InvalidOperationException($"Job {job.Id} has no release to package.");
            var tracks = job
                .Tracks.Where(track => track.State is TrackState.Done)
                .Select(track => track.Track)
                .ToImmutableArray();
            var cover = await covers.FetchAsync(release.CoverUrl, cancellationToken);
            var (details, enrichmentFailure) = await EnrichAsync(
                job.Id,
                release,
                cancellationToken
            );
            var lyrics = await FindLyricsAsync(release, tracks, cancellationToken);
            var layout = link is TrackLink ? AudioLayout.Track : AudioLayout.Album;
            var file = await output.PackageAudioAsync(
                job.Id,
                new AudioPackage(release, tracks, layout, cover, details, lyrics),
                cancellationToken
            );
            return (file, enrichmentFailure);
        }

        private async ValueTask<(ReleaseDetails? Details, EnrichmentFailure? Failure)> EnrichAsync(
            JobId jobId,
            Release release,
            CancellationToken cancellationToken
        )
        {
            (ReleaseDetails? Details, EnrichmentFailure? Failure) outcome =
                await enricher.EnrichAsync(release, cancellationToken) switch
                {
                    ReleaseDetails found => (found, null),
                    NotEnriched missed => (null, missed.Failure),
                    null => throw Unreachable.NullUnion(),
                };
            if (outcome.Failure is { } failure)
                LogNotEnriched(jobId.Value, failure);

            metrics.RecordEnrichment(outcome.Failure);
            return outcome;
        }

        private PackagedFile PackageVideo(Job job, VideoId videoId)
        {
            var info = job.KeptVideo
                ?? throw new InvalidOperationException(
                    $"Job {job.Id} has no kept video to package."
                );
            return output.PackageVideo(job.Id, videoId, info);
        }

        private async ValueTask<ImmutableDictionary<int, TrackLyrics>> FindLyricsAsync(
            Release release,
            ImmutableArray<ReleaseTrack> tracks,
            CancellationToken cancellationToken
        )
        {
            var outcomes = await lyricsSource.FindAsync(release, tracks, cancellationToken);
            var found = ImmutableDictionary.CreateBuilder<int, TrackLyrics>();
            foreach (var (number, outcome) in outcomes)
            {
                metrics.RecordLyrics(outcome);
                if (outcome is TrackLyrics lyrics)
                    found.Add(number, lyrics);
            }

            return found.ToImmutable();
        }

        private async ValueTask<AdvanceJobsOutcome> FailAsync(
            Job job,
            RemoteFailure failure,
            JobMetrics.StepRun run,
            CancellationToken cancellationToken
        )
        {
            run.Fail(YGrabTelemetry.ErrorType(failure));
            var now = timeProvider.GetUtcNow();
            if (failure is not RemoteFailure.RateLimited)
                return Pause(await FailJobAsync(job, failure, now, cancellationToken));

            // The cooldown goes first, so a shutdown before the job save still keeps the cooldown
            var (hit, _) = await cooldown.UpdateAsync(current => current.Hit(failure.Reason, now));
            LogCooldownStarted(hit.Strikes, hit.Until, failure.Reason);
            await FailJobAsync(job, failure, now, cancellationToken);
            return hit.Until is { } until ? new WaitUntil(until, now) : new Stepped();
        }

        private async ValueTask<Job?> FailJobAsync(
            Job job,
            RemoteFailure failure,
            DateTimeOffset now,
            CancellationToken cancellationToken
        )
        {
            var failed = await jobs.UpdateAsync(
                job.Id,
                current => current.Fail(failure, now),
                cancellationToken
            );
            LogStepFailed(
                job.Id.Value,
                failed?.State.GetType().Name ?? REMOVED_STATE,
                failure.Reason
            );
            return failed;
        }

        private AdvanceJobsOutcome Pause(Job? job)
        {
            var pause = timeProvider.GetUtcNow() + Pacing.Pause(random.Next(Pacing.PAUSE_CHOICES));
            return job?.RetryAt is { } retryAt
                ? new WaitUntil(retryAt, pause)
                : new WaitUntil(pause, pause);
        }

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Job {Id} is now {State} after a failed call: {Reason}"
        )]
        private partial void LogStepFailed(Guid id, string state, string reason);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Job {Id} was removed during a step that failed"
        )]
        private partial void LogRemovedStepFailed(Guid id, Exception exception);

        [LoggerMessage(
            Level = LogLevel.Information,
            Message = "Job {Id} is packaged without provider tags: {Failure}"
        )]
        private partial void LogNotEnriched(Guid id, EnrichmentFailure failure);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "YouTube rate-limited us. Strike {Strikes}, no call until {Until}: {Reason}"
        )]
        private partial void LogCooldownStarted(int strikes, DateTimeOffset? until, string reason);
    }
}
