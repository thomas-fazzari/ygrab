// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cooldown;

/// <summary>
/// Each change is applied and published under one lock, so the changes keep their order.
/// </summary>
/// <remarks>
/// The store write runs after the lock, since no lock covers I/O. It ignores shutdown, so no call
/// follows a rate limit.
/// </remarks>
internal sealed class CooldownHolder(ChangeFeed feed, IJobStore store)
{
    private readonly Lock _lock = new();

    public Domain.Cooldown Current
    {
        get => Volatile.Read(ref field);
        private set;
    } = Domain.Cooldown.None;

    /// <summary>
    /// Sets the cooldown without a store write.
    /// </summary>
    public void Load(Domain.Cooldown cooldown)
    {
        lock (_lock)
        {
            Current = cooldown;
            feed.Publish(new CooldownChanged(cooldown));
        }
    }

    public async ValueTask<(Domain.Cooldown Current, bool Changed)> UpdateAsync(
        Func<Domain.Cooldown, Domain.Cooldown> change
    )
    {
        var (updated, changed) = Apply(change);
        if (changed)
            await store.SaveAsync(() => Current, CancellationToken.None);

        return (updated, changed);
    }

    private (Domain.Cooldown Current, bool Changed) Apply(
        Func<Domain.Cooldown, Domain.Cooldown> change
    )
    {
        lock (_lock)
        {
            var updated = change(Current);
            if (updated == Current)
                return (updated, false);

            Current = updated;
            feed.Publish(new CooldownChanged(updated));
            return (updated, true);
        }
    }
}
