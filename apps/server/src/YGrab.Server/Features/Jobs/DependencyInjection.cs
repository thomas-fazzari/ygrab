// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.DependencyInjection.Extensions;

namespace YGrab.Server.Features.Jobs;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddJobsFeature()
        {
            services.TryAddSingleton(Random.Shared);
            services.AddSingleton<JobRegistry>();
            services.AddSingleton<JobRemoval>();
            services.AddSingleton<ActiveStep>();
            services.AddSingleton<JobMetrics>();
            return services;
        }
    }
}
