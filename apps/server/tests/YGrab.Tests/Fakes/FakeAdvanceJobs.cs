// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Engine;
using YGrab.Engine.Jobs;

namespace YGrab.Tests.Fakes;

/// <summary>
/// Answers the first call with a given step and every later call with <see cref="AdvanceJobs.Idle"/>.
/// </summary>
internal sealed class FakeAdvanceJobs(TimeProvider time, Func<AdvanceJobs.AdvanceJobsOutcome> first)
    : IRequestHandler<AdvanceJobs.AdvanceJobsRequest, AdvanceJobs.AdvanceJobsOutcome>
{
    private int _calls;

    public TaskCompletionSource<DateTimeOffset> SecondCall { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ValueTask<AdvanceJobs.AdvanceJobsOutcome> HandleAsync(
        AdvanceJobs.AdvanceJobsRequest request,
        CancellationToken cancellationToken
    )
    {
        var call = Interlocked.Increment(ref _calls);
        if (call == 1)
            return ValueTask.FromResult(first());

        SecondCall.TrySetResult(time.GetUtcNow());
        return ValueTask.FromResult<AdvanceJobs.AdvanceJobsOutcome>(new AdvanceJobs.Idle());
    }
}
