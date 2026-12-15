// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Cooldown.GetCooldown;

internal sealed class GetCooldownHandler(CooldownHolder cooldown)
    : IRequestHandler<GetCooldownQuery, Domain.Cooldown>
{
    public ValueTask<Domain.Cooldown> HandleAsync(
        GetCooldownQuery request,
        CancellationToken cancellationToken
    ) => ValueTask.FromResult(cooldown.Current);
}
