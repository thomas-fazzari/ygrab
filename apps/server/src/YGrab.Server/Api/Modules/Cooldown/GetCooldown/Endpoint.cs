// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts;
using YGrab.Server.Api.Common.Serialization;
using YGrab.Server.Features.Cooldown.GetCooldown;

namespace YGrab.Server.Api.Modules.Cooldown.GetCooldown;

internal static class GetCooldownEndpoint
{
    internal static async Task<Ok<CooldownDto>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken
    ) => TypedResults.Ok((await sender.Send(new GetCooldownQuery(), cancellationToken)).ToDto());
}
