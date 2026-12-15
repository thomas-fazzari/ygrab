// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.Mime;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.StaticFiles;
using YGrab.Domain;
using YGrab.Server.Api.Common.Errors;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.GetJobFile;
using FeatureNotFound = YGrab.Server.Features.Cqrs.NotFound;

namespace YGrab.Server.Api.Modules.Jobs.GetJobFile;

internal static class GetJobFileEndpoint
{
    private static readonly FileExtensionContentTypeProvider _contentTypes = new();

    internal static async Task<Results<PhysicalFileHttpResult, ProblemHttpResult>> HandleAsync(
        Guid id,
        IRequestHandler<GetJobFileQuery, GetJobFileOutcome> handler,
        CancellationToken cancellationToken
    )
    {
        var outcome = await handler.HandleAsync(
            new GetJobFileQuery(new JobId(id)),
            cancellationToken
        );
        return outcome switch
        {
            JobFile file => TypedResults.PhysicalFile(
                file.Path,
                ContentTypeOf(file.Name),
                file.Name,
                enableRangeProcessing: true
            ),
            FeatureNotFound => Problems.NotFound(),
            NotReady => Problems.Of(StatusCodes.Status409Conflict, "not-ready", "Not ready"),
            Expired => Problems.Of(StatusCodes.Status410Gone, "expired", "Expired"),
            null => throw Unreachable.NullUnion(),
        };
    }

    private static string ContentTypeOf(string fileName) =>
        _contentTypes.TryGetContentType(fileName, out var contentType)
            ? contentType
            : MediaTypeNames.Application.Octet;
}
