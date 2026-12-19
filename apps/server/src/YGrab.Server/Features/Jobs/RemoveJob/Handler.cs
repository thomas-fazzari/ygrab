// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.RemoveJob;

internal sealed class RemoveJobHandler(JobRemoval removal)
    : ICommandHandler<RemoveJobCommand, RemoveJobOutcome>
{
    public async ValueTask<RemoveJobOutcome> Handle(
        RemoveJobCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        return await removal.RemoveAsync(command.Id) ? new Removed() : new NotFound();
    }
}
