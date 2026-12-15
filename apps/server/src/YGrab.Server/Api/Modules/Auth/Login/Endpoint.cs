// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Auth;

namespace YGrab.Server.Api.Modules.Auth.Login;

internal static class LoginEndpoint
{
    internal static async Task<
        Results<NoContent, UnauthorizedHttpResult, StatusCodeHttpResult>
    > HandleAsync(
        LoginRequest request,
        TokenStore tokens,
        WrongTokenLimiter limiter,
        HttpContext context
    )
    {
        if (!limiter.CanTry(context))
            return TypedResults.StatusCode(StatusCodes.Status429TooManyRequests);

        if (tokens.MatchingHash(request.Token) is not { } hash)
        {
            limiter.CountWrong(context);
            return TypedResults.Unauthorized();
        }

        await SessionCookie.SignInAsync(context, hash);
        return TypedResults.NoContent();
    }
}
