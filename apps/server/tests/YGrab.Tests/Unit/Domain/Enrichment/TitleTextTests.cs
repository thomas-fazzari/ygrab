// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Tests.Unit.Domain;

public sealed class TitleTextTests
{
    [Theory]
    [InlineData("Don\u2019t Stop Me Now!", "don't stop me now")]
    [InlineData("...Baby One More Time", "baby one more time")]
    [InlineData("Simon & Garfunkel", "simon and garfunkel")]
    [InlineData("Half-Edition Blues", "half edition blues")]
    [InlineData("Song -Deluxe", "song deluxe")]
    [InlineData("Song- Deluxe", "song deluxe")]
    [InlineData("Song -", "song")]
    [InlineData("Song - Live - Remastered 2011", "song live")]
    public void A_normalized_title_keeps_its_words_in_lower_case(string title, string expected) =>
        TitleText.Normalize(title).Should().Be(expected);

    [Theory]
    [InlineData("Song (Album Version) Live", "song live")]
    [InlineData("Song (Album Version (Explicit)) Live", "song live")]
    [InlineData("Song (Album Version", "song")]
    [InlineData("Song (Explicit)", "song")]
    [InlineData("Song (Explicit Live)", "song explicit live")]
    [InlineData("Song (Explicit", "song explicit")]
    public void A_plain_title_drops_the_notes_of_a_provider(string title, string expected) =>
        TitleText.Plain(title).Should().Be(expected);

    [Theory]
    [InlineData("Song (Deluxe) Live", "Song Live")]
    [InlineData("(Deluxe) Song", "Song")]
    [InlineData("(Deluxe Edition)", "(Deluxe Edition)")]
    public void A_stripped_title_drops_its_edition_brackets(string title, string expected) =>
        TitleText.StripEdition(title).Should().Be(expected);

    [Theory]
    [InlineData("Song (feat. A) [Deluxe] Live", "Song Live")]
    [InlineData("Song (Live)", "Song (Live)")]
    public void A_query_drops_credits_and_editions_and_keeps_the_rest(
        string title,
        string expected
    ) => TitleText.Query(title).Should().Be(expected);
}
