// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Diagnostics;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Diagnostics.GetStatus;

namespace YGrab.Server.Api.Modules.Diagnostics.GetStatus;

internal static class GetStatusEndpoint
{
    internal static async Task<Ok<StatusDto>> HandleAsync(
        IRequestHandler<GetStatusQuery, GetStatusOutcome> handler,
        CancellationToken cancellationToken
    )
    {
        var status = await handler.HandleAsync(new GetStatusQuery(), cancellationToken);
        return TypedResults.Ok(
            new StatusDto(
                status.Usage.StartedAt,
                ImmutableArray.CreateRange(status.Components, component => new ComponentDto(
                    component.Name,
                    component.Version
                )),
                status.Usage.DataBytes,
                status.Usage.FreeBytes
            )
        );
    }
}
