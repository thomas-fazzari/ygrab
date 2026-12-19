// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cooldown.GetCooldown;

internal sealed class GetCooldownHandler(CooldownHolder cooldown)
    : IQueryHandler<GetCooldownQuery, Domain.Cooldown>
{
    public ValueTask<Domain.Cooldown> Handle(
        GetCooldownQuery query,
        CancellationToken cancellationToken
    ) => ValueTask.FromResult(cooldown.Current);
}
