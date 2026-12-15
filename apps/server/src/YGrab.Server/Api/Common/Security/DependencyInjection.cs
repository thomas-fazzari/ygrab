// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Api.Common.Security;

internal static class DependencyInjection
{
    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseSecurityHeaders() =>
            app.Use(
                (context, next) =>
                {
                    context.Response.OnStarting(SecurityHeaders.AddAsync, context);
                    return next(context);
                }
            );
    }
}
