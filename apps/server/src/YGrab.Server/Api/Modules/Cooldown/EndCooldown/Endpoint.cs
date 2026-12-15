// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Server.Features.Cooldown.EndCooldown;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Api.Modules.Cooldown.EndCooldown;

internal static class EndCooldownEndpoint
{
    internal static async Task<NoContent> HandleAsync(
        IRequestHandler<EndCooldownCommand, Done> handler,
        CancellationToken cancellationToken
    )
    {
        await handler.HandleAsync(new EndCooldownCommand(), cancellationToken);
        return TypedResults.NoContent();
    }
}
