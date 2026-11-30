// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// Looks up the lyrics of tracks at a provider of lyrics.
/// </summary>
public interface ILyricsSource
{
    /// <summary>
    /// Finds the lyrics of each track at the provider.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A track without lyrics, and a provider that is down, slow or overloaded, give
    /// <see cref="NoLyrics"/>, so a lookup never fails the job.
    /// </para>
    /// <para>
    /// The source pauses between its own requests. Only a cancellation of
    /// <paramref name="cancellationToken"/> throws.
    /// </para>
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
    /// <summary>
    /// The provider flags the track as instrumental.
    /// </summary>
    Instrumental = 0,

    /// <summary>
    /// The provider has no lyrics for the track.
    /// </summary>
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
