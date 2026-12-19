// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Jobs;
using YGrab.Domain;
using YGrab.Server.Api.Common.Errors;
using YGrab.Server.Api.Common.Serialization;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Features.Jobs.GetJob;
using FeatureNotFound = YGrab.Server.Features.Cqrs.NotFound;

namespace YGrab.Server.Api.Modules.Jobs.GetJob;

internal static class GetJobEndpoint
{
    internal static async Task<Results<Ok<JobDto>, ProblemHttpResult>> HandleAsync(
        Guid id,
        ISender sender,
        IRetentionSource retention,
        CancellationToken cancellationToken
    ) =>
        await sender.Send(new GetJobQuery(new JobId(id)), cancellationToken) switch
        {
            Job job => TypedResults.Ok(job.ToDto(retention.Current)),
            FeatureNotFound => Problems.NotFound(),
            null => throw Unreachable.NullUnion(),
        };
}
