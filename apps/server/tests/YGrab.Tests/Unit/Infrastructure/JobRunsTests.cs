// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using YGrab.Server.Features;
using YGrab.Server.Features.Jobs.AdvanceJobs;
using YGrab.Server.Infrastructure.Workers;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Unit.Infrastructure;

public sealed class JobRunsTests
{
    private static readonly TimeSpan _pause = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _retry = TimeSpan.FromMinutes(10);

    [Fact(Timeout = 5_000)]
    public async Task A_ring_ends_the_wait_for_a_retry_once_the_pause_is_over()
    {
        var time = new TimerWatchingTimeProvider(TestTime.Start, watchedDueTime: _pause);
        var signal = new JobSignal();
        var advance = new FakeAdvanceJobs(time, () =>
            new WaitUntil(TestTime.Start + _retry, NotBefore: TestTime.Start + _pause)
        );
        signal.Ring();

        var woken = await RunUntilSecondStepAsync(
            advance,
            signal,
            time,
            _pause,
            TestContext.Current.CancellationToken
        );

        woken.Should().Be(TestTime.Start + _pause);
    }

    [Fact(Timeout = 5_000)]
    public async Task Without_a_ring_the_wait_lasts_until_the_retry()
    {
        var time = new TimerWatchingTimeProvider(TestTime.Start, watchedDueTime: _retry);
        var advance = new FakeAdvanceJobs(time, () =>
            new WaitUntil(TestTime.Start + _retry, NotBefore: TestTime.Start)
        );

        var woken = await RunUntilSecondStepAsync(
            advance,
            new JobSignal(),
            time,
            _retry,
            TestContext.Current.CancellationToken
        );

        woken.Should().Be(TestTime.Start + _retry);
    }

    [Fact(Timeout = 5_000)]
    public async Task A_failed_step_runs_again_after_the_failure_delay()
    {
        var time = new TimerWatchingTimeProvider(TestTime.Start);
        var advance = new FakeAdvanceJobs(time, () => throw new InvalidOperationException());

        var woken = await RunUntilSecondStepAsync(
            advance,
            new JobSignal(),
            time,
            JobRuns.FailureDelay,
            TestContext.Current.CancellationToken
        );

        woken.Should().Be(TestTime.Start + JobRuns.FailureDelay);
    }

    private static async Task<DateTimeOffset> RunUntilSecondStepAsync(
        FakeAdvanceJobs advance,
        JobSignal signal,
        TimerWatchingTimeProvider time,
        TimeSpan advanceBy,
        CancellationToken cancellation
    )
    {
        using var runs = new JobRuns(advance, signal, time, NullLogger<JobRuns>.Instance);
        await runs.StartAsync(cancellation);
        await time.FirstTimer.Task.WaitAsync(cancellation);

        time.Advance(advanceBy);
        var woken = await advance.SecondCall.Task.WaitAsync(cancellation);

        await runs.StopAsync(cancellation);
        return woken;
    }
}
