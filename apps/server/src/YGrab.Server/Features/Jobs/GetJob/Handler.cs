// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.GetJob;

internal sealed class GetJobHandler(JobRegistry jobs) : IRequestHandler<GetJobQuery, GetJobOutcome>
{
    public ValueTask<GetJobOutcome> HandleAsync(
        GetJobQuery request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);

        return ValueTask.FromResult<GetJobOutcome>(
            jobs.Get(request.Id) is { } job ? job : new NotFound()
        );
    }
}
