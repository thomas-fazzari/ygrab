// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Diagnostics.GetStatus;

internal sealed class GetStatusHandler(IEnumerable<IComponentVersions> versions, IServerUsage usage)
    : IRequestHandler<GetStatusQuery, GetStatusOutcome>
{
    public async ValueTask<GetStatusOutcome> HandleAsync(
        GetStatusQuery request,
        CancellationToken cancellationToken
    )
    {
        var reads = versions.Select(source => source.ReadAsync(cancellationToken).AsTask());
        var components = await Task.WhenAll(reads);
        return new GetStatusOutcome([.. components.SelectMany(list => list)], usage.Read());
    }
}
