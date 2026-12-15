// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;

namespace YGrab.Server.Api.Modules.Auth.Logout;

internal static class LogoutEndpoint
{
    internal static async Task<NoContent> HandleAsync(HttpContext context)
    {
        await SessionCookie.SignOutAsync(context);
        return TypedResults.NoContent();
    }
}
