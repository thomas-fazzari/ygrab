// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.ListJobs;

internal sealed class ListJobsHandler(JobRegistry jobs)
    : IRequestHandler<ListJobsQuery, ListJobsOutcome>
{
    public ValueTask<ListJobsOutcome> HandleAsync(
        ListJobsQuery request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);

        return ValueTask.FromResult<ListJobsOutcome>(
            request.FinishedLimit is < 1 or > ListJobsQuery.MAX_FINISHED_LIMIT
                ? new Invalid(
                    nameof(ListJobsQuery.FinishedLimit),
                    ListJobsQuery.FINISHED_LIMIT_CODE
                )
                : new Listed(jobs.List(request.FinishedLimit))
        );
    }
}
