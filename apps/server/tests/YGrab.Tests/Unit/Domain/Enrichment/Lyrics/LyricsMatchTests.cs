// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Tests.Unit.Domain;

public sealed class LyricsMatchTests
{
    private const string PLAIN = "words";
    private const string SYNCED = "[00:01.00]words\n[00:02.50]more words";
    private const string SYNCED_PAST_END = "[00:01.00]words\n[59:00.00]more words";

    private static readonly ReleaseTrack _track = Samples.Release(1).Tracks[0];

    private static TimeSpan Tolerance => _track.Duration!.Value * LyricsMatch.DURATION_TOLERANCE;

    [Fact]
    public void A_candidate_is_valid_only_within_the_duration_tolerance()
    {
        var inside = Candidate(Tolerance * 0.9, plain: PLAIN);
        var outside = Candidate(Tolerance * 1.1, plain: PLAIN);
        var unknown = new LyricsCandidate(Duration: null, Instrumental: false, PLAIN, Synced: null);

        LyricsMatch.Pick(_track, [outside, unknown]).Value.Should().BeOfType<NoValidCandidate>();
        LyricsMatch
            .Pick(_track, [outside, inside])
            .Value.Should()
            .Be(new TrackLyrics(PLAIN, Synced: false));
    }

    [Fact]
    public void Usable_synced_lyrics_win_over_a_closer_candidate_with_plain_lyrics()
    {
        var closer = Candidate(TimeSpan.Zero, plain: PLAIN);
        var synced = Candidate(Tolerance * 0.5, plain: PLAIN, synced: SYNCED);

        var pick = LyricsMatch.Pick(_track, [closer, synced]);

        pick.Value.Should().Be(new TrackLyrics(SYNCED, Synced: true));
    }

    [Fact]
    public void Synced_lyrics_that_run_past_the_end_of_the_track_fall_back_to_the_plain_lyrics()
    {
        var withPlain = Candidate(TimeSpan.Zero, plain: PLAIN, synced: SYNCED_PAST_END);
        var withoutPlain = Candidate(TimeSpan.Zero, synced: SYNCED_PAST_END);

        LyricsMatch
            .Pick(_track, [withPlain])
            .Value.Should()
            .Be(new TrackLyrics(PLAIN, Synced: false));
        LyricsMatch.Pick(_track, [withoutPlain]).Value.Should().BeOfType<NoValidCandidate>();
    }

    [Theory]
    [InlineData("[00:nan]words")]
    [InlineData("[00:Infinity]words")]
    [InlineData("[00:60.00]words")]
    public void A_tag_with_non_finite_or_out_of_range_seconds_is_not_a_timestamp(string synced)
    {
        var candidate = Candidate(TimeSpan.Zero, plain: PLAIN, synced: synced);

        LyricsMatch
            .Pick(_track, [candidate])
            .Value.Should()
            .Be(new TrackLyrics(PLAIN, Synced: false));
    }

    [Fact]
    public void A_candidate_without_lyrics_is_valid_only_when_it_is_instrumental()
    {
        var empty = Candidate(TimeSpan.Zero, plain: " ");
        var instrumental = Candidate(TimeSpan.Zero, instrumental: true);

        LyricsMatch.Pick(_track, [empty]).Value.Should().BeOfType<NoValidCandidate>();
        LyricsMatch
            .Pick(_track, [empty, instrumental])
            .Value.Should()
            .BeOfType<InstrumentalTrack>();
    }

    private static LyricsCandidate Candidate(
        TimeSpan gap,
        string? plain = null,
        string? synced = null,
        bool instrumental = false
    ) => new(_track.Duration + gap, instrumental, plain, synced);
}
