// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using YGrab.Domain;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Infrastructure.Integrations.Lrclib;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Unit.Infrastructure;

public sealed class LrclibLyricsSourceTests : IDisposable
{
    private const string EXACT_BODY = """
        {"duration":201,"instrumental":false,"plainLyrics":"words","syncedLyrics":null}
        """;

    private readonly FakeHttpClientFactory _http = new(new Uri(LrclibLyricsSource.BASE_ADDRESS));
    private readonly TimerWatchingTimeProvider _time = new(
        TestTime.Start,
        LrclibLyricsSource.LyricsPause
    );

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _http.Dispose();

    [Fact]
    public async Task A_search_without_a_valid_candidate_falls_back_to_the_exact_record()
    {
        _http.Bodies["/api/search"] = "[]";
        _http.Bodies["/api/get"] = EXACT_BODY;
        var release = Samples.Release(1);

        var lookup = Source().FindAsync(release, release.Tracks, Cancellation).AsTask();
        await _time.FirstTimer.Task;
        _time.Advance(LrclibLyricsSource.LyricsPause);

        var outcomes = await lookup;
        outcomes[1].Value.Should().Be(new TrackLyrics("words", Synced: false));
        _http.Paths.Should().Equal("/api/search", "/api/get");
    }

    [Fact]
    public async Task An_overloaded_server_gives_the_remaining_tracks_the_same_failure_without_a_request()
    {
        _http.Statuses["/api/search"] = HttpStatusCode.ServiceUnavailable;
        var release = Samples.Release(2);

        var outcomes = await Source().FindAsync(release, release.Tracks, Cancellation);

        outcomes
            .Values.Select(outcome => outcome.Value)
            .Should()
            .AllBeEquivalentTo(new NoLyrics(LyricsFailure.Overloaded));
        outcomes.Keys.Should().BeEquivalentTo([1, 2]);
        _http.Paths.Should().ContainSingle();
    }

    private LrclibLyricsSource Source() =>
        new(_http, _time, NullLogger<LrclibLyricsSource>.Instance);
}
