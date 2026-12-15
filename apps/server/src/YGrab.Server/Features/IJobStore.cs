// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Features;

public interface IJobStore
{
    ValueTask<JobSnapshot> LoadAsync(CancellationToken cancellationToken);

    ValueTask InsertAsync(Job job, CancellationToken cancellationToken);

    /// <summary>
    /// Writes the whole job that <paramref name="current"/> returns when the write runs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The job is read at write time, so two saves that race leave the newest job.
    /// </para>
    /// <para>
    /// A null job writes nothing, so a job that <see cref="DeleteAsync"/> removed stays removed.
    /// </para>
    /// </remarks>
    ValueTask SaveAsync(Func<Job?> current, CancellationToken cancellationToken);

    ValueTask DeleteAsync(JobId id, CancellationToken cancellationToken);

    ValueTask SaveAsync(Func<Domain.Cooldown> current, CancellationToken cancellationToken);
}

public sealed record JobSnapshot(ImmutableArray<Job> Jobs, Domain.Cooldown Cooldown);
