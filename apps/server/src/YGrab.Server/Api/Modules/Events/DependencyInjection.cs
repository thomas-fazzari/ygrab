// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Api.Modules.Events.StreamEvents;

namespace YGrab.Server.Api.Modules.Events;

internal static class DependencyInjection
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapEvents()
        {
            endpoints.MapGet("/events", StreamEventsEndpoint.Stream);
            return endpoints;
        }
    }
}
