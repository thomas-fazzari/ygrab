// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

public static class GetJob
{
    public sealed record GetJobRequest(JobId Id) : IQuery<GetJobOutcome>;

    public readonly union GetJobOutcome(Job, NotFound);

    internal sealed class Handler(JobRegistry jobs) : IRequestHandler<GetJobRequest, GetJobOutcome>
    {
        public ValueTask<GetJobOutcome> HandleAsync(
            GetJobRequest request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return ValueTask.FromResult<GetJobOutcome>(
                jobs.Get(request.Id) is { } job ? job : new NotFound()
            );
        }
    }
}
