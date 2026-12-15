// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.AdvanceJobs;

namespace YGrab.Tests.Fakes;

/// <summary>
/// Answers the first call with a given step and every later call with <see cref="Idle"/>.
/// </summary>
internal sealed class FakeAdvanceJobs(TimeProvider time, Func<AdvanceJobsOutcome> first)
    : IRequestHandler<AdvanceJobsCommand, AdvanceJobsOutcome>
{
    private int _calls;

    public TaskCompletionSource<DateTimeOffset> SecondCall { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ValueTask<AdvanceJobsOutcome> HandleAsync(
        AdvanceJobsCommand request,
        CancellationToken cancellationToken
    )
    {
        var call = Interlocked.Increment(ref _calls);
        if (call == 1)
            return ValueTask.FromResult(first());

        SecondCall.TrySetResult(time.GetUtcNow());
        return ValueTask.FromResult<AdvanceJobsOutcome>(new Idle());
    }
}
