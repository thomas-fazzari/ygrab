// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.AdvanceJobs;

namespace YGrab.Server.Infrastructure.Workers;

/// <summary>
/// Advances the jobs one step at a time, so YouTube sees one call at a time.
/// </summary>
/// <remarks>
/// This loop owns every wait. <see cref="AdvanceJobsHandler"/> only says how long to wait.
/// </remarks>
internal sealed partial class JobRuns(
    IRequestHandler<AdvanceJobsCommand, AdvanceJobsOutcome> advanceJobs,
    JobSignal signal,
    TimeProvider timeProvider,
    ILogger<JobRuns> logger
) : BackgroundLoop
{
    internal static readonly TimeSpan FailureDelay = TimeSpan.FromMinutes(1);

    protected override async Task RunAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StepAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogStepFailed(logger, exception);
                await Task.Delay(FailureDelay, timeProvider, stoppingToken);
            }
        }
    }

    private async Task StepAsync(CancellationToken cancellationToken)
    {
        switch (await advanceJobs.HandleAsync(new AdvanceJobsCommand(), cancellationToken))
        {
            case Idle:
                await signal.WaitAsync(cancellationToken);
                break;
            case WaitUntil wait:
                await WaitAsync(wait, cancellationToken);
                break;
            case Stepped:
                break;
            default:
                throw Unreachable.NullUnion();
        }
    }

    // A ring after the pause ends the wait, in case a client removed the waiting job
    private async Task WaitAsync(WaitUntil wait, CancellationToken cancellationToken)
    {
        await Task.Delay(Remaining(wait.NotBefore), timeProvider, cancellationToken);
        var rest = Remaining(wait.At);
        if (rest == TimeSpan.Zero)
            return;

        using var timeout = new CancellationTokenSource(rest, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeout.Token
        );
        try
        {
            await signal.WaitAsync(linked.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
    }

    private TimeSpan Remaining(DateTimeOffset at)
    {
        var remaining = at - timeProvider.GetUtcNow();
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Advancing the jobs failed")]
    private static partial void LogStepFailed(ILogger logger, Exception exception);
}
