// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Jobs;
using YGrab.Domain;
using YGrab.Server.Api.Common.Errors;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.MoveJob;
using FeatureNotFound = YGrab.Server.Features.Cqrs.NotFound;

namespace YGrab.Server.Api.Modules.Jobs.MoveJob;

internal static class MoveJobEndpoint
{
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id,
        MoveJobRequest request,
        IRequestHandler<MoveJobCommand, MoveJobOutcome> handler,
        CancellationToken cancellationToken
    )
    {
        Destination to = request.Before is { } before
            ? new Destination.Before(new JobId(before))
            : new Destination.Last();
        return await handler.HandleAsync(
            new MoveJobCommand(new JobId(id), to),
            cancellationToken
        ) switch
        {
            Moved => TypedResults.NoContent(),
            FeatureNotFound => Problems.NotFound(),
            NotMovable => Problems.Of(StatusCodes.Status409Conflict, "not-movable", "Not movable"),
            null => throw Unreachable.NullUnion(),
        };
    }
}
