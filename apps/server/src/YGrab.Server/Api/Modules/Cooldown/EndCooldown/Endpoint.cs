// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Server.Features.Cooldown.EndCooldown;

namespace YGrab.Server.Api.Modules.Cooldown.EndCooldown;

internal static class EndCooldownEndpoint
{
    internal static async Task<NoContent> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken
    )
    {
        await sender.Send(new EndCooldownCommand(), cancellationToken);
        return TypedResults.NoContent();
    }
}
