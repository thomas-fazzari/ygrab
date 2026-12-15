// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Api.Common.Errors;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddErrorHandling()
        {
            services.AddProblemDetails();
            services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
            services.AddExceptionHandler<GlobalExceptionHandler>();
            // The middleware still logs and tags every exception except a malformed request
            services.Configure<ExceptionHandlerOptions>(options =>
                options.SuppressDiagnosticsCallback = context =>
                    context.Exception is Microsoft.AspNetCore.Http.BadHttpRequestException
            );
            return services;
        }
    }

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseErrorHandling()
        {
            app.UseExceptionHandler();
            app.UseStatusCodePages();
            return app;
        }
    }
}
