// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Jobs;

namespace YGrab.Tests.Fakes;

internal sealed class FakeLyricsSource : ILyricsSource
{
    public List<IReadOnlyList<ReleaseTrack>> Lookups { get; } = [];

    public ValueTask<ImmutableDictionary<int, LyricsOutcome>> FindAsync(
        Release release,
        IReadOnlyList<ReleaseTrack> tracks,
        CancellationToken cancellationToken
    )
    {
        Lookups.Add(tracks);
        return ValueTask.FromResult(ImmutableDictionary<int, LyricsOutcome>.Empty);
    }
}
