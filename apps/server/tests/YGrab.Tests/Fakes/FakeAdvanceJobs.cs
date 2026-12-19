// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Mediator;
using YGrab.Server.Features.Jobs.AdvanceJobs;

namespace YGrab.Tests.Fakes;

/// <summary>
/// Answers the first <see cref="AdvanceJobsCommand"/> with a given step and every later one with
/// <see cref="Idle"/>.
/// </summary>
/// <remarks>
/// It throws for every other message.
/// </remarks>
internal sealed class FakeAdvanceJobs(TimeProvider time, Func<AdvanceJobsOutcome> first) : ISender
{
    private int _calls;

    public TaskCompletionSource<DateTimeOffset> SecondCall { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ValueTask<TResponse> Send<TResponse>(
        ICommand<TResponse> command,
        CancellationToken cancellationToken = default
    ) =>
        command is not AdvanceJobsCommand
            ? throw Unexpected(command)
            : ValueTask.FromResult((TResponse)(object)Advance());

    public ValueTask<TResponse> Send<TResponse>(
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default
    ) => throw Unexpected(request);

    public ValueTask<TResponse> Send<TResponse>(
        IQuery<TResponse> query,
        CancellationToken cancellationToken = default
    ) => throw Unexpected(query);

    public ValueTask<object?> Send(object message, CancellationToken cancellationToken = default) =>
        throw Unexpected(message);

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
        IStreamQuery<TResponse> query,
        CancellationToken cancellationToken = default
    ) => throw Unexpected(query);

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
        IStreamRequest<TResponse> request,
        CancellationToken cancellationToken = default
    ) => throw Unexpected(request);

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
        IStreamCommand<TResponse> command,
        CancellationToken cancellationToken = default
    ) => throw Unexpected(command);

    public IAsyncEnumerable<object?> CreateStream(
        object message,
        CancellationToken cancellationToken = default
    ) => throw Unexpected(message);

    private AdvanceJobsOutcome Advance()
    {
        var call = Interlocked.Increment(ref _calls);
        if (call == 1)
            return first();

        SecondCall.TrySetResult(time.GetUtcNow());
        return new Idle();
    }

    private static NotSupportedException Unexpected(object message) =>
        new($"The fake handles only {nameof(AdvanceJobsCommand)}, not {message.GetType().Name}.");
}
