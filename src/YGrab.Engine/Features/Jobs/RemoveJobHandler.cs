// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// Cancels a job and deletes it, with its row and its files.
/// </summary>
public static class RemoveJob
{
    public sealed record RemoveJobRequest(JobId Id) : ICommand<RemoveJobOutcome>;

    public sealed record Removed;

    public readonly union RemoveJobOutcome(Removed, NotFound);

    internal sealed class Handler(JobRemoval removal)
        : IRequestHandler<RemoveJobRequest, RemoveJobOutcome>
    {
        public async ValueTask<RemoveJobOutcome> HandleAsync(
            RemoveJobRequest request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return await removal.RemoveAsync(request.Id) ? new Removed() : new NotFound();
        }
    }
}
