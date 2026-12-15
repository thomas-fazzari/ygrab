// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.StaticFiles;

namespace YGrab.Server.Api.Common.StaticFiles;

internal static class DependencyInjection
{
    private const string INDEX_FILE = "index.html";

    // The web build names each file under it after a hash of its content
    private const string HASHED_ASSETS = "/assets";
    private const string CACHE_FOREVER = "public, max-age=31536000, immutable";
    private const string CHECK_EACH_TIME = "no-cache";

    private static readonly StaticFileOptions _webFiles = new() { OnPrepareResponse = SetCaching };

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseWebFiles() => app.UseStaticFiles(_webFiles);
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapWebFiles()
        {
            endpoints.MapFallbackToFile(INDEX_FILE, _webFiles);
            return endpoints;
        }
    }

    // The browser revalidates any other file, so a new build applies at once
    private static void SetCaching(StaticFileResponseContext context) =>
        context.Context.Response.Headers.CacheControl =
            context.Context.Request.Path.StartsWithSegments(HASHED_ASSETS, StringComparison.Ordinal)
                ? CACHE_FOREVER
                : CHECK_EACH_TIME;
}
