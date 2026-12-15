// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Configuration;
using YGrab.Server.Features.Jobs;
using static YGrab.Server.Configuration.ConfigurationBinding;

namespace YGrab.Server.Infrastructure.Configuration;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInfrastructureOptions()
        {
            services
                .AddOptions<StorageOptions>()
                .BindConfiguration(StorageOptions.SECTION_NAME, FailOnUnknownKeys)
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<StorageOptions>, StorageOptionsValidator>();
            services
                .AddOptions<JobsOptions>()
                .BindConfiguration(JobsOptions.SECTION_NAME, FailOnUnknownKeys)
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<JobsOptions>, JobsOptionsValidator>();
            services
                .AddOptions<YtDlpOptions>()
                .BindConfiguration(YtDlpOptions.SECTION_NAME, FailOnUnknownKeys)
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<YtDlpOptions>, YtDlpOptionsValidator>();
            services.AddSingleton(typeof(LastValidOptions<>));
            services.AddSingleton<IRetentionSource, OptionsRetentionSource>();
            return services;
        }
    }
}
