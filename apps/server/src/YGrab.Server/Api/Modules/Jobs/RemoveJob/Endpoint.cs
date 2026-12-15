// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Domain;
using YGrab.Server.Api.Common.Errors;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.RemoveJob;
using FeatureNotFound = YGrab.Server.Features.Cqrs.NotFound;

namespace YGrab.Server.Api.Modules.Jobs.RemoveJob;

internal static class RemoveJobEndpoint
{
    internal static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id,
        IRequestHandler<RemoveJobCommand, RemoveJobOutcome> handler,
        CancellationToken cancellationToken
    ) =>
        await handler.HandleAsync(new RemoveJobCommand(new JobId(id)), cancellationToken) switch
        {
            Removed => TypedResults.NoContent(),
            FeatureNotFound => Problems.NotFound(),
            null => throw Unreachable.NullUnion(),
        };
}
