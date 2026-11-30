// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

public static class ListJobs
{
    public const int MAX_LIMIT = 1000;

    public const string LIMIT_CODE = "list_jobs.limit_out_of_range";

    public sealed record ListJobsRequest(int Limit) : IQuery<ListJobsOutcome>;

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
                request.Limit is < 1 or > MAX_LIMIT
                    ? new Invalid(nameof(ListJobsRequest.Limit), LIMIT_CODE)
                    : new Listed(jobs.List(request.Limit))
            );
        }
    }
}
