// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Jobs;

namespace YGrab.Server.Infrastructure.Output;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddOutput()
        {
            // ATL settings are process-wide
            ATL.Settings.OutputStacktracesToConsole = false;
            ATL.Settings.DisplayValueSeparator = TrackTagger.VALUE_SEPARATOR;

            services.AddSingleton<IJobOutput, JobOutput>();
            return services;
        }
    }
}
