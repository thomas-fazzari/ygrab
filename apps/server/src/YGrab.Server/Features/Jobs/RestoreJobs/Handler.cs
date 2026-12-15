// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cooldown;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.RestoreJobs;

/// <summary>
/// A job that a stopped process interrupted goes back to the queue with its tracks.
/// </summary>
internal sealed class RestoreJobsHandler(
    JobRegistry jobs,
    CooldownHolder cooldown,
    IJobStore store,
    JobSignal signal
) : IRequestHandler<RestoreJobsCommand, Done>
{
    public async ValueTask<Done> HandleAsync(
        RestoreJobsCommand request,
        CancellationToken cancellationToken
    )
    {
        var snapshot = await store.LoadAsync(cancellationToken);

        var restored = ImmutableArray.CreateBuilder<Job>(snapshot.Jobs.Length);
        foreach (var job in snapshot.Jobs)
        {
            var requeued = job.Requeue();
            if (requeued != job)
                await store.SaveAsync(() => requeued, cancellationToken);

            restored.Add(requeued);
        }

        jobs.Load(restored.MoveToImmutable());
        cooldown.Load(snapshot.Cooldown);
        signal.Ring();
        return new Done();
    }
}
