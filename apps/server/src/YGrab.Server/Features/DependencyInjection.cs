// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.DependencyInjection.Extensions;
using YGrab.Server.Features.Cooldown;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;

namespace YGrab.Server.Features;

public static class YGrabFeaturesServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddYGrabFeatures()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<ChangeFeed>();
            services.AddSingleton<JobSignal>();
            return services.AddJobsFeature().AddCooldownFeature().AddHandlers();
        }

        private IServiceCollection AddHandlers()
        {
            services.AddMediator(options => options.GenerateTypesAsInternal = true);
            services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(HandlerBehavior<,>));
            return services;
        }
    }
}
