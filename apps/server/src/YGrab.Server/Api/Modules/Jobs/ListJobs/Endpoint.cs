// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Jobs;
using YGrab.Server.Api.Common.Serialization;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Features.Jobs.ListJobs;

namespace YGrab.Server.Api.Modules.Jobs.ListJobs;

internal static class ListJobsEndpoint
{
    internal static async Task<Results<Ok<ImmutableArray<JobDto>>, ProblemHttpResult>> HandleAsync(
        int? finishedLimit,
        IRequestHandler<ListJobsQuery, ListJobsOutcome> handler,
        IRetentionSource retention,
        CancellationToken cancellationToken
    )
    {
        var outcome = await handler.HandleAsync(
            new ListJobsQuery(finishedLimit ?? ListJobsQuery.MAX_FINISHED_LIMIT),
            cancellationToken
        );
        return outcome switch
        {
            Listed listed => TypedResults.Ok(
                ImmutableArray.CreateRange(listed.Jobs, job => job.ToDto(retention.Current))
            ),
            Invalid invalid => JobProblems.Validation(invalid),
            null => throw Unreachable.NullUnion(),
        };
    }
}
