// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Server.Kestrel.Core;
using YGrab.Server.Api.Common.Errors;
using YGrab.Server.Api.Common.Proxy;
using YGrab.Server.Api.Common.Security;
using YGrab.Server.Api.Common.Serialization;
using YGrab.Server.Api.Common.StaticFiles;
using YGrab.Server.Api.Modules.Auth;
using YGrab.Server.Api.Modules.Cooldown;
using YGrab.Server.Api.Modules.Diagnostics;
using YGrab.Server.Api.Modules.Events;
using YGrab.Server.Api.Modules.Health;
using YGrab.Server.Api.Modules.Jobs;

namespace YGrab.Server.Api;

internal static class DependencyInjection
{
    internal const string API_PREFIX = "/api";

    internal const int MAX_REQUEST_BODY_BYTES = 64 * 1024;

    extension(IServiceCollection services)
    {
        public IServiceCollection AddYGrabEndpoints()
        {
            services.AddApiJson();
            services.AddErrorHandling();
            services.AddHealthChecks();
            services.AddTrustedProxies();
            services.Configure<KestrelServerOptions>(options =>
            {
                options.AddServerHeader = false;
                options.Limits.MaxRequestBodySize = MAX_REQUEST_BODY_BYTES;
            });
            return services;
        }
    }

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseYGrabHttp()
        {
            app.UseForwardedHeaders();
            app.UseHsts();
            app.UseSecurityHeaders();
            app.UseErrorHandling();
            app.UseWebFiles();
            return app;
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapYGrabEndpoints()
        {
            var api = endpoints.MapGroup(API_PREFIX);
            if (
                !endpoints
                    .ServiceProvider.GetRequiredService<IOptions<AuthOptions>>()
                    .Value.Disabled
            )
            {
                api.RequireAuthorization(Modules.Auth.DependencyInjection.POLICY_NAME);
            }

            api.AddEndpointFilter<OriginFilter>();
            api.MapJobs()
                .MapCooldown()
                .MapEvents()
                .MapDiagnostics()
                .MapSession()
                .MapHealth()
                .MapFallback("{**rest}", () => TypedResults.NotFound());

            // The fallback of the web client matches after the API fallback, which is more specific
            endpoints.MapWebFiles();
            return endpoints;
        }
    }
}
