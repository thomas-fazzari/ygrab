// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Diagnostics.GetStatus;

internal sealed class GetStatusHandler(IEnumerable<IComponentVersions> versions, IServerUsage usage)
    : IQueryHandler<GetStatusQuery, GetStatusOutcome>
{
    public async ValueTask<GetStatusOutcome> Handle(
        GetStatusQuery query,
        CancellationToken cancellationToken
    )
    {
        var reads = versions.Select(source => source.ReadAsync(cancellationToken).AsTask());
        var components = await Task.WhenAll(reads);
        return new GetStatusOutcome([.. components.SelectMany(list => list)], usage.Read());
    }
}
