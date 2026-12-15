// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Diagnostics;

namespace YGrab.Server.Infrastructure.Diagnostics;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInfrastructureDiagnostics()
        {
            services.AddSingleton<IComponentVersions, ToolVersions>();
            services.AddSingleton<IServerUsage, ServerUsageProbe>();
            return services;
        }
    }
}
