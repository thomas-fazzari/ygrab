// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cooldown;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCooldownFeature()
        {
            services.AddSingleton<CooldownHolder>();
            return services;
        }
    }
}
