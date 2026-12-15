// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Domain;
using YGrab.Server.Api.Common.Errors;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.RetryJob;
using FeatureNotFound = YGrab.Server.Features.Cqrs.NotFound;

namespace YGrab.Server.Api.Modules.Jobs.RetryJob;

internal static class RetryJobEndpoint
{
    internal static async Task<Results<Accepted, ProblemHttpResult>> HandleAsync(
        Guid id,
        IRequestHandler<RetryJobCommand, RetryJobOutcome> handler,
        CancellationToken cancellationToken
    ) =>
        await handler.HandleAsync(new RetryJobCommand(new JobId(id)), cancellationToken) switch
        {
            Retried => TypedResults.Accepted(new Uri($"/api/jobs/{id}", UriKind.Relative)),
            FeatureNotFound => Problems.NotFound(),
            NotRetryable => Problems.Of(
                StatusCodes.Status409Conflict,
                "not-retryable",
                "Not retryable"
            ),
            AlreadyGrabbed grabbed => JobProblems.AlreadyGrabbed(grabbed),
            null => throw Unreachable.NullUnion(),
        };
}
