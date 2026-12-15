// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Features.Jobs;

public interface ILyricsSource
{
    /// <summary>
    /// A track without lyrics, or a provider that is down, slow or overloaded, gives
    /// <see cref="NoLyrics"/>, so a lookup never fails the job.
    /// </summary>
    /// <remarks>
    /// The source pauses between its own requests. Only a cancellation of
    /// <paramref name="cancellationToken"/> throws.
    /// </remarks>
    /// <returns>The outcome of each track, by <see cref="ReleaseTrack.Number"/>.</returns>
    ValueTask<ImmutableDictionary<int, LyricsOutcome>> FindAsync(
        Release release,
        IReadOnlyList<ReleaseTrack> tracks,
        CancellationToken cancellationToken
    );
}

public readonly union LyricsOutcome(TrackLyrics, NoLyrics);

public sealed record NoLyrics(LyricsFailure Failure);

public enum LyricsFailure
{
    Instrumental = 0,

    NotFound = 1,

    /// <summary>
    /// The track has no duration, artist or title, or a duration out of range, so no request is sent.
    /// </summary>
    Skipped = 2,

    /// <summary>
    /// The provider did not answer in time, or sent an unexpected status or an unreadable body.
    /// </summary>
    Unreachable = 3,

    /// <summary>
    /// The provider refused the request because of its load or a rate limit.
    /// </summary>
    Overloaded = 4,
}
