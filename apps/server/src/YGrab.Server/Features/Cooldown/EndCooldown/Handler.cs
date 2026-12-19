// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Cooldown.EndCooldown;

internal sealed class EndCooldownHandler(
    CooldownHolder cooldown,
    JobSignal signal,
    TimeProvider timeProvider
) : ICommandHandler<EndCooldownCommand, Done>
{
    public async ValueTask<Done> Handle(
        EndCooldownCommand command,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var (_, ended) = await cooldown.UpdateAsync(current =>
            current.IsActiveAt(now) ? current.End() : current
        );
        if (ended)
            signal.Ring();

        return default;
    }
}
