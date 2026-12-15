// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Features.Jobs.ExpireJobs;

namespace YGrab.Server.Infrastructure.Workers;

/// <summary>
/// Runs <see cref="ExpireJobsHandler"/> at start and then every <see cref="SweepInterval"/>.
/// </summary>
internal sealed partial class JobSweeper(
    IRequestHandler<ExpireJobsCommand, Done> expireJobs,
    IRetentionSource retention,
    TimeProvider timeProvider,
    ILogger<JobSweeper> logger
) : BackgroundLoop
{
    internal static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(10);

    protected override async Task RunAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SweepInterval, timeProvider);
        do
        {
            await SweepAsync(stoppingToken);
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        try
        {
            await expireJobs.HandleAsync(
                new ExpireJobsCommand(retention.Current),
                cancellationToken
            );
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogSweepFailed(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Expiring the old jobs failed")]
    private static partial void LogSweepFailed(ILogger logger, Exception exception);
}
