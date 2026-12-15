// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Text.Json.Serialization.Metadata;
using YGrab.Domain;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;

namespace YGrab.Server.Infrastructure.Integrations.Lrclib;

/// <summary>
/// Finds the lyrics of each track at LRCLIB.
/// </summary>
/// <remarks>
/// <para>
/// A search on the first artist and the title without its edition and credit brackets finds the
/// candidates. When none is valid, a second request asks for the exact record by artist, title,
/// album and duration.
/// </para>
/// <para>
/// An unreachable or overloaded LRCLIB stops the run. The remaining tracks get the same failure
/// without a request, and the lyrics found before are kept.
/// </para>
/// </remarks>
internal sealed partial class LrclibLyricsSource(
    IHttpClientFactory clients,
    TimeProvider timeProvider,
    ILogger<LrclibLyricsSource> logger
) : ILyricsSource
{
    internal const string CLIENT_NAME = "lrclib";
    internal const string BASE_ADDRESS = "https://lrclib.net/";
    internal const string USER_AGENT_PRODUCT = "YGrab";
    internal const string PROJECT_URL = "https://github.com/thomas-fazzari/ygrab";
    internal const int MAX_RESPONSE_BYTES = 1024 * 1024;
    internal const int MAX_RETRIES = 1;

    internal static readonly TimeSpan LyricsPause = TimeSpan.FromMilliseconds(500);
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private const int MIN_SECONDS = 1;
    private const int MAX_SECONDS = 3600;

    public async ValueTask<ImmutableDictionary<int, LyricsOutcome>> FindAsync(
        Release release,
        IReadOnlyList<ReleaseTrack> tracks,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(release);
        ArgumentNullException.ThrowIfNull(tracks);

        var session = new Session(clients.CreateClient(CLIENT_NAME));
        var outcomes = ImmutableDictionary.CreateBuilder<int, LyricsOutcome>();
        LyricsFailure? halt = null;
        foreach (var track in tracks)
        {
            if (halt is { } stopped)
            {
                outcomes[track.Number] = new NoLyrics(stopped);
                continue;
            }

            var outcome = await FindTrackAsync(session, release, track, cancellationToken);
            outcomes[track.Number] = outcome;
            if (
                outcome is NoLyrics
                {
                    Failure: LyricsFailure.Unreachable or LyricsFailure.Overloaded
                } failed
            )
            {
                halt = failed.Failure;
                LogStopped(failed.Failure);
            }
        }

        return outcomes.ToImmutable();
    }

    private async ValueTask<LyricsOutcome> FindTrackAsync(
        Session session,
        Release release,
        ReleaseTrack track,
        CancellationToken cancellationToken
    )
    {
        if (QueryOf(track) is not { } query)
            return new NoLyrics(LyricsFailure.Skipped);

        var search = await GetAsync(
            session,
            SearchPath(query),
            LrclibJson.Default.LrclibRecordArray,
            cancellationToken
        );
        if (search.Body is not { } records)
            return new NoLyrics(search.Failure);

        if (Outcome(LyricsMatch.Pick(track, records.Select(ToCandidate))) is { } found)
            return found;

        var exact = await GetAsync(
            session,
            ExactPath(query, release.Title),
            LrclibJson.Default.LrclibRecord,
            cancellationToken
        );
        if (exact.Body is not { } record)
            return new NoLyrics(exact.Failure);

        return Outcome(LyricsMatch.Pick(track, [ToCandidate(record)]))
            ?? new NoLyrics(LyricsFailure.NotFound);
    }

    private async ValueTask<Reply<T>> GetAsync<T>(
        Session session,
        string path,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken
    )
        where T : class
    {
        if (session.Requested)
            await Task.Delay(LyricsPause, timeProvider, cancellationToken);

        session.Requested = true;
        using var limit = new CancellationTokenSource(RequestTimeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            limit.Token
        );
        try
        {
            using var response = await session.Client.GetAsync(
                new Uri(path, UriKind.Relative),
                linked.Token
            );
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    return Reply<T>.Missed(LyricsFailure.NotFound);
                case HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests:
                    LogOverloaded((int)response.StatusCode);
                    return Reply<T>.Missed(LyricsFailure.Overloaded);
                case not HttpStatusCode.OK:
                    LogUnexpectedStatus((int)response.StatusCode);
                    return Reply<T>.Missed(LyricsFailure.Unreachable);
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(linked.Token);
            var body = JsonSerializer.Deserialize(bytes, typeInfo);
            if (body is not null)
                return Reply<T>.Found(body);

            LogUnreadable();
            return Reply<T>.Missed(LyricsFailure.Unreachable);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRequestFailed(exception);
            return Reply<T>.Missed(LyricsFailure.Unreachable);
        }
    }

    private static Query? QueryOf(ReleaseTrack track)
    {
        if (track.Duration is not { } duration || track.Artists.IsDefaultOrEmpty)
            return null;

        var artist = track.Artists[0];
        var title = TitleText.Query(track.Title);
        var seconds = (int)Math.Round(duration.TotalSeconds, MidpointRounding.AwayFromZero);
        if (
            string.IsNullOrWhiteSpace(artist)
            || string.IsNullOrWhiteSpace(title)
            || seconds is < MIN_SECONDS or > MAX_SECONDS
        )
        {
            return null;
        }

        return new Query(title, artist, seconds);
    }

    private static string SearchPath(Query query) =>
        $"api/search?track_name={Uri.EscapeDataString(query.Title)}&artist_name={Uri.EscapeDataString(query.Artist)}";

    private static string ExactPath(Query query, string album) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"api/get?track_name={Uri.EscapeDataString(query.Title)}&artist_name={Uri.EscapeDataString(query.Artist)}&album_name={Uri.EscapeDataString(album)}&duration={query.Seconds}"
        );

    private static LyricsCandidate ToCandidate(LrclibRecord record) =>
        new(
            record.Duration is > 0 and < int.MaxValue
                ? TimeSpan.FromSeconds(record.Duration.Value)
                : null,
            record.Instrumental == true,
            record.PlainLyrics,
            record.SyncedLyrics
        );

    private static LyricsOutcome? Outcome(LyricsPick pick) =>
        pick switch
        {
            TrackLyrics lyrics => lyrics,
            InstrumentalTrack => new NoLyrics(LyricsFailure.Instrumental),
            NoValidCandidate => null,
            null => throw Unreachable.NullUnion(),
        };

    private sealed record Query(string Title, string Artist, int Seconds);

    private sealed class Session(HttpClient client)
    {
        public HttpClient Client { get; } = client;

        public bool Requested { get; set; }
    }

    /// <param name="Failure">The failure of a request without a body.</param>
    private readonly record struct Reply<T>(T? Body, LyricsFailure Failure)
        where T : class
    {
        public static Reply<T> Found(T body) => new(body, default);

        public static Reply<T> Missed(LyricsFailure failure) => new(null, failure);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "LRCLIB is {Failure}, so the remaining tracks of the job get no lyrics"
    )]
    private partial void LogStopped(LyricsFailure failure);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "LRCLIB answered with the status {Status}, so it is overloaded"
    )]
    private partial void LogOverloaded(int status);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "LRCLIB answered with the unexpected status {Status}"
    )]
    private partial void LogUnexpectedStatus(int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LRCLIB sent an empty body")]
    private partial void LogUnreadable();

    [LoggerMessage(Level = LogLevel.Warning, Message = "A request to LRCLIB failed")]
    private partial void LogRequestFailed(Exception exception);
}
