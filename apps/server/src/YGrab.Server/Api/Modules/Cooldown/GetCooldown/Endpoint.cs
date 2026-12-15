// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts;
using YGrab.Server.Api.Common.Serialization;
using YGrab.Server.Features.Cooldown.GetCooldown;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Api.Modules.Cooldown.GetCooldown;

internal static class GetCooldownEndpoint
{
    internal static async Task<Ok<CooldownDto>> HandleAsync(
        IRequestHandler<GetCooldownQuery, Domain.Cooldown> handler,
        CancellationToken cancellationToken
    ) =>
        TypedResults.Ok(
            (await handler.HandleAsync(new GetCooldownQuery(), cancellationToken)).ToDto()
        );
}
