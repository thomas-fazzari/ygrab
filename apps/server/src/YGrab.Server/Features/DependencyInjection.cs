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
            // Skips the open generic decorators, which implement the handler interfaces too
            var handlers = typeof(YGrabFeaturesServiceCollectionExtensions)
                .Assembly.GetTypes()
                .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericType: false });
            foreach (var handler in handlers)
            {
                foreach (var contract in handler.GetInterfaces().Where(IsHandlerInterface))
                {
                    var decorator = typeof(HandlerDecorator<,>).MakeGenericType(
                        contract.GetGenericArguments()
                    );
                    services.TryAddSingleton(handler);
                    services.AddSingleton(contract, provider =>
                        ActivatorUtilities.CreateInstance(
                            provider,
                            decorator,
                            provider.GetRequiredService(handler)
                        )
                    );
                }
            }
            return services;
        }
    }

    private static bool IsHandlerInterface(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequestHandler<,>);
}
