// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using YGrab.Server.Api.Modules.Health.GetHealth;

namespace YGrab.Server.Api.Modules.Health;

internal static class DependencyInjection
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapHealth()
        {
            endpoints
                .MapHealthChecks(
                    "/health",
                    new HealthCheckOptions { ResponseWriter = GetHealthEndpoint.WriteAsync }
                )
                .AllowAnonymous();
            return endpoints;
        }
    }
}
