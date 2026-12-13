// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// The job keeps the files that it still holds, and a track whose file is gone downloads again.
/// </summary>
/// <remarks>
/// <para>
/// The registry applies the change under its lock, so a second call or a sweep between the check
/// and the change gives <see cref="NotRetryable"/>.
/// </para>
/// <para>
/// Unless the job forces its link, a retry refuses a link that another job covers since the job
/// failed.
/// </para>
/// </remarks>
public static class RetryJob
{
    public sealed record RetryJobRequest(JobId Id) : ICommand<RetryJobOutcome>;

    public sealed record Retried;

    public sealed record NotRetryable : Failure;

    public readonly union RetryJobOutcome(Retried, NotFound, NotRetryable, AlreadyGrabbed);

    internal sealed class Handler(
        JobRegistry jobs,
        IAudioSource audio,
        IVideoSource videos,
        JobSignal signal
    ) : IRequestHandler<RetryJobRequest, RetryJobOutcome>
    {
        public async ValueTask<RetryJobOutcome> HandleAsync(
            RetryJobRequest request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            if (jobs.Get(request.Id) is not { } job)
                return new NotFound();

            if (!job.CanRetry)
                return new NotRetryable();

            if (jobs.FindCover(job) is { } previous)
                return new AlreadyGrabbed(previous);

            var gone = Gone(job);
            var retried = false;
            Job? updated;
            try
            {
                updated = await jobs.UpdateAsync(
                    job.Id,
                    current =>
                    {
                        retried = current.CanRetry;
                        return retried ? current.Retry(gone) : current;
                    },
                    cancellationToken
                );
            }
            finally
            {
                // The job is queued in memory even when its save fails, so the runner must wake
                if (retried)
                    signal.Ring();
            }

            if (updated is null)
                return new NotFound();

            return retried ? new Retried() : new NotRetryable();
        }

        private HashSet<VideoId> Gone(Job job) =>
            job.Request switch
            {
                JobRequest.Video video when videos.FindKept(job.Id, video.VideoId) is null =>
                [
                    video.VideoId,
                ],
                JobRequest.Video => [],
                JobRequest.Audio =>
                [
                    .. job
                        .Tracks.Where(track =>
                            track.State is TrackState.Done
                            && !audio.IsDownloaded(job.Id, track.Track.VideoId)
                        )
                        .Select(track => track.Track.VideoId),
                ],
            };
    }
}
