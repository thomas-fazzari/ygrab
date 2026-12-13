// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// The job keeps the files that it still holds, and a track whose file is gone downloads again.
/// </summary>
/// <remarks>
/// Unless the job forces its link, a retry refuses a link that another job covers since the job
/// failed.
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

            var gone = Gone(job);
            RetryJobOutcome outcome = new NotFound();
            try
            {
                await jobs.UpdateAsync(
                    job.Id,
                    current =>
                    {
                        outcome = Check(current);
                        return outcome is Retried ? current.Retry(gone) : current;
                    },
                    cancellationToken
                );
            }
            finally
            {
                // The job is queued in memory even when its save fails, so the runner must wake
                if (outcome is Retried)
                    signal.Ring();
            }

            return outcome;
        }

        private RetryJobOutcome Check(Job job)
        {
            if (!job.CanRetry || jobs.IsReserved(job.Id))
                return new NotRetryable();

            return jobs.FindCover(job) is { } previous
                ? new AlreadyGrabbed(previous)
                : new Retried();
        }

        private HashSet<VideoId> Gone(Job job) =>
            job.Work switch
            {
                JobWork.Video { Request.VideoId: var videoId }
                    when videos.FindKept(job.Id, videoId) is null => [videoId],
                JobWork.Video => [],
                JobWork.Audio { Resolved: null } => [],
                JobWork.Audio { Resolved.Tracks: var tracks } =>
                [
                    .. tracks
                        .Where(track =>
                            track.State is TrackState.Done
                            && !audio.IsDownloaded(job.Id, track.Track.VideoId)
                        )
                        .Select(track => track.Track.VideoId),
                ],
            };
    }
}
