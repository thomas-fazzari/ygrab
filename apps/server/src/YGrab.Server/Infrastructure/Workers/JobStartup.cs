// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.RestoreJobs;

namespace YGrab.Server.Infrastructure.Workers;

/// <summary>
/// Loads the stored jobs before the sweeper and the runner start.
/// </summary>
internal sealed class JobStartup(IRequestHandler<RestoreJobsCommand, Done> restore) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken) =>
        await restore.HandleAsync(new RestoreJobsCommand(), cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
