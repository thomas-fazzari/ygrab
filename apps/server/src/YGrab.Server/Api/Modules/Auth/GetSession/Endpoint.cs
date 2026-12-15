// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Auth;

namespace YGrab.Server.Api.Modules.Auth.GetSession;

internal static class GetSessionEndpoint
{
    internal static Ok<SessionDto> Handle(IOptions<AuthOptions> options) =>
        TypedResults.Ok(new SessionDto(AuthEnabled: !options.Value.Disabled));
}
