// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.RemoveJob;

internal sealed class RemoveJobHandler(JobRemoval removal)
    : IRequestHandler<RemoveJobCommand, RemoveJobOutcome>
{
    public async ValueTask<RemoveJobOutcome> HandleAsync(
        RemoveJobCommand request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);

        return await removal.RemoveAsync(request.Id) ? new Removed() : new NotFound();
    }
}
