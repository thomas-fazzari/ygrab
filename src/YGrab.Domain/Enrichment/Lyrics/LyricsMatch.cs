// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

/// <param name="Duration">The duration, or null when the provider has none.</param>
/// <param name="Plain">The lyrics without timestamps, or null.</param>
/// <param name="Synced">The lyrics in LRC format, or null.</param>
public sealed record LyricsCandidate(
    TimeSpan? Duration,
    bool Instrumental,
    string? Plain,
    string? Synced
);

/// <summary>
/// The track is instrumental, so no lyrics is the right answer.
/// </summary>
public sealed record InstrumentalTrack;

/// <summary>
/// No candidate is the same recording with lyrics or an instrumental flag.
/// </summary>
public sealed record NoValidCandidate;

public readonly union LyricsPick(TrackLyrics, InstrumentalTrack, NoValidCandidate);

/// <summary>
/// Picks the candidate of a lyrics provider that is the same recording as a track.
/// </summary>
/// <remarks>
/// <para>
/// A candidate is valid when its duration is within <see cref="DURATION_TOLERANCE"/> of the track
/// duration and it has lyrics or is instrumental.
/// </para>
/// <para>
/// Synced lyrics are usable when no timestamp is after the end of the track. Otherwise the
/// candidate gives its plain lyrics. The best candidate has usable synced lyrics, then the smallest
/// duration gap.
/// </para>
/// </remarks>
public static class LyricsMatch
{
    internal const double DURATION_TOLERANCE = 0.05;

    private const char TAG_OPENER = '[';
    private const char TAG_CLOSER = ']';
    private const char TIME_SEPARATOR = ':';

    public static LyricsPick Pick(ReleaseTrack track, IEnumerable<LyricsCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(candidates);

        if (track.Duration is not { } length)
            return new NoValidCandidate();

        var valid = candidates
            .Select(candidate => Resolve(length, candidate))
            .OfType<Resolved>()
            .OrderByDescending(resolved => resolved.Lyrics?.Synced == true)
            .ThenBy(resolved => resolved.Gap)
            .ToList();
        if (valid.Count == 0)
            return new NoValidCandidate();

        if (valid[0].Lyrics is { } lyrics)
            return lyrics;

        return new InstrumentalTrack();
    }

    private static Resolved? Resolve(TimeSpan length, LyricsCandidate candidate)
    {
        if (candidate.Duration is not { } duration)
            return null;

        var gap = (duration - length).Duration();
        if (gap > length * DURATION_TOLERANCE)
            return null;

        var lyrics = Usable(length, candidate);
        return lyrics is null && !candidate.Instrumental ? null : new Resolved(lyrics, gap);
    }

    private static TrackLyrics? Usable(TimeSpan length, LyricsCandidate candidate)
    {
        if (candidate.Synced is { } synced && EndsWithin(length, synced))
            return new TrackLyrics(synced, Synced: true);

        return string.IsNullOrWhiteSpace(candidate.Plain)
            ? null
            : new TrackLyrics(candidate.Plain, Synced: false);
    }

    private static bool EndsWithin(TimeSpan length, string lrc) =>
        !string.IsNullOrWhiteSpace(lrc) && LastTimestamp(lrc) <= length;

    /// <returns>The latest timestamp of the last timestamped line, or <see cref="TimeSpan.MaxValue"/> when no line has one.</returns>
    private static TimeSpan LastTimestamp(string lrc)
    {
        var last = TimeSpan.MaxValue;
        foreach (var line in lrc.EnumerateLines())
        {
            if (LineTimestamp(line) is { } stamp)
                last = stamp;
        }

        return last;
    }

    private static TimeSpan? LineTimestamp(ReadOnlySpan<char> line)
    {
        TimeSpan? latest = null;
        var rest = line.TrimStart();
        while (rest.Length > 0 && rest[0] == TAG_OPENER)
        {
            var end = rest.IndexOf(TAG_CLOSER);
            if (end < 0 || Timestamp(rest[1..end]) is not { } stamp)
                break;

            latest = latest is { } known && known > stamp ? known : stamp;
            rest = rest[(end + 1)..];
        }

        return latest;
    }

    private static TimeSpan? Timestamp(ReadOnlySpan<char> tag)
    {
        var colon = tag.IndexOf(TIME_SEPARATOR);
        if (
            colon < 0
            || !int.TryParse(
                tag[..colon],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var minutes
            )
            || !double.TryParse(
                tag[(colon + 1)..],
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var seconds
            )
            || seconds is not (>= 0 and < 60)
        )
        {
            return null;
        }

        return TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds);
    }

    private readonly record struct Resolved(TrackLyrics? Lyrics, TimeSpan Gap);
}
