// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Features.Jobs;

public interface ICatalog
{
    /// <returns>The release, which lists only the track for a <see cref="TrackLink"/>.</returns>
    ValueTask<CatalogLookup> FindAsync(MusicLink link, CancellationToken cancellationToken);
}

public readonly union CatalogLookup(Release, RemoteFailure);
