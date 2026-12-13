// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

public static class ListJobs
{
    public const int MAX_FINISHED_LIMIT = 1000;

    public const string FINISHED_LIMIT_CODE = "list_jobs.finished_limit_out_of_range";

    public sealed record ListJobsRequest(int FinishedLimit) : IQuery<ListJobsOutcome>;

    public sealed record Listed(ImmutableArray<Job> Jobs);

    public readonly union ListJobsOutcome(Listed, Invalid);

    internal sealed class Handler(JobRegistry jobs)
        : IRequestHandler<ListJobsRequest, ListJobsOutcome>
    {
        public ValueTask<ListJobsOutcome> HandleAsync(
            ListJobsRequest request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return ValueTask.FromResult<ListJobsOutcome>(
                request.FinishedLimit is < 1 or > MAX_FINISHED_LIMIT
                    ? new Invalid(nameof(ListJobsRequest.FinishedLimit), FINISHED_LIMIT_CODE)
                    : new Listed(jobs.List(request.FinishedLimit))
            );
        }
    }
}
