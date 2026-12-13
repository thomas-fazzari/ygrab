// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Logging;
using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// Expires the finished jobs that are older than their retention and deletes their files.
/// </summary>
/// <remarks>
/// <para>
/// A ready or incomplete job becomes expired and stays in the history, without its file.
/// </para>
/// <para>
/// A job that finished longer ago than <see cref="Retention.History"/> is removed with its row
/// and its files.
/// </para>
/// <para>
/// A failed job keeps its state and loses its folder.
/// </para>
/// </remarks>
public static partial class ExpireJobs
{
    public sealed record ExpireJobsRequest(Retention Retention) : ICommand<Done>;

    internal sealed partial class Handler(
        JobRegistry jobs,
        IJobOutput output,
        JobRemoval removal,
        TimeProvider timeProvider,
        ILogger<Handler> logger
    ) : IRequestHandler<ExpireJobsRequest, Done>
    {
        public async ValueTask<Done> HandleAsync(
            ExpireJobsRequest request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            var now = timeProvider.GetUtcNow();
            foreach (var job in jobs.List(int.MaxValue))
            {
                try
                {
                    await SweepAsync(job.Id, request.Retention, now, cancellationToken);
                }
                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                {
                    LogSweepFailed(job.Id.Value, exception);
                }
            }

            return new Done();
        }

        private async ValueTask SweepAsync(
            JobId id,
            Retention retention,
            DateTimeOffset now,
            CancellationToken cancellationToken
        )
        {
            if (jobs.Get(id) is not { } job)
                return;

            var remove = retention.RemovedAt(job) < now;
            if (!remove && !IsDue(job, retention, now))
                return;

            if (!jobs.TryReserve(job))
                return;

            try
            {
                if (remove)
                    await removal.RemoveAsync(id);
                else
                    await ExpireAsync(id, cancellationToken);
            }
            finally
            {
                jobs.Unreserve(id);
            }
        }

        private async ValueTask ExpireAsync(JobId id, CancellationToken cancellationToken)
        {
            // The folder goes first, so a failed delete leaves the job to the next sweep
            output.Delete(id);
            await jobs.UpdateAsync(id, current => current.Expire(), cancellationToken);
        }

        private static bool IsDue(Job job, Retention retention, DateTimeOffset now) =>
            job.State is not JobState.Expired && retention.ExpiresAt(job) < now;

        [LoggerMessage(Level = LogLevel.Error, Message = "Sweeping the job {Id} failed")]
        private partial void LogSweepFailed(Guid id, Exception exception);
    }
}
