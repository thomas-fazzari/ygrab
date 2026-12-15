// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Infrastructure.Workers;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddWorkers()
        {
            services.AddHostedService<JobStartup>();
            services.AddHostedService<JobSweeper>();
            services.AddHostedService<JobRuns>();
            return services;
        }
    }
}
