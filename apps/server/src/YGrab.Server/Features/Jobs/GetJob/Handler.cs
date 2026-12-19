// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.GetJob;

internal sealed class GetJobHandler(JobRegistry jobs) : IQueryHandler<GetJobQuery, GetJobOutcome>
{
    public ValueTask<GetJobOutcome> Handle(GetJobQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return ValueTask.FromResult<GetJobOutcome>(
            jobs.Get(query.Id) is { } job ? job : new NotFound()
        );
    }
}
