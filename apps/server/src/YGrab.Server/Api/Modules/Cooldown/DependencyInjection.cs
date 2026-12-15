// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Api.Modules.Cooldown.EndCooldown;
using YGrab.Server.Api.Modules.Cooldown.GetCooldown;

namespace YGrab.Server.Api.Modules.Cooldown;

internal static class DependencyInjection
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapCooldown()
        {
            endpoints.MapGet("/cooldown", GetCooldownEndpoint.HandleAsync);
            endpoints.MapDelete("/cooldown", EndCooldownEndpoint.HandleAsync);
            return endpoints;
        }
    }
}
