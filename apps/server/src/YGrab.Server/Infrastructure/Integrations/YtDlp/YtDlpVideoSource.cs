// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json.Serialization;
using YGrab.Domain;
using YGrab.Server.Configuration;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Infrastructure.Output;

namespace YGrab.Server.Infrastructure.Integrations.YtDlp;

/// <summary>
/// Runs one yt-dlp process per video, which downloads, merges and embeds in one call.
/// </summary>
/// <remarks>
/// <para>
/// yt-dlp prints the title and the channel. A video without a title gets its id as title.
/// </para>
/// <para>
/// The tracks folder gets <see cref="INFO_FILE_NAME"/> first and the video file after it, through
/// <see cref="TrackFiles"/>, so a video file there always has its info.
/// </para>
/// <para>
/// A live stream that is still running ends with exit code 0 and no file, and gives an
/// unavailable failure.
/// </para>
/// </remarks>
internal sealed class YtDlpVideoSource(YtDlpRunner runner, IOptions<StorageOptions> storage)
    : IVideoSource
{
    internal const string LIVE_MESSAGE = "The video is live now. Grab it once the stream ends.";
    internal const string INFO_FILE_NAME = "video.json";

    internal static readonly TimeSpan VideoTimeout = TimeSpan.FromHours(3);

    private const string THUMBNAIL_FORMAT = "jpg";
    private const string PROGRESS_DELTA = "1";
    private const string LIVE_FILTER = "!is_live";

    private const string INFO_TAG = "info";
    private const string LIVE_TAG = "live";
    private const string LIVE_TRUE = "True";

    public VideoInfo? FindKept(JobId jobId, VideoId videoId)
    {
        ArgumentNullException.ThrowIfNull(videoId);

        var infoPath = Path.Combine(storage.Value.TracksDirectory(jobId), INFO_FILE_NAME);
        if (!File.Exists(infoPath))
            return null;

        return storage.Value.FindTrackFile(jobId, videoId) is null
            ? null
            : ParseInfo(File.ReadAllText(infoPath), videoId);
    }

    public async ValueTask<VideoDownload> DownloadAsync(
        JobId jobId,
        VideoId videoId,
        VideoQuality quality,
        Action<double> progress,
        CancellationToken cancellationToken
    )
    {
        string[] arguments =
        [
            "--match-filters",
            LIVE_FILTER,
            "--embed-metadata",
            "--embed-chapters",
            "--embed-thumbnail",
            "--convert-thumbnails",
            THUMBNAIL_FORMAT,
            "--progress-delta",
            PROGRESS_DELTA,
            "--print",
            $"pre_process:{LIVE_TAG} %(is_live)s",
            "--print",
            $"after_move:{INFO_TAG} %(.{{title,channel}})j",
        ];

        using var download = await runner.DownloadAsync(
            jobId,
            videoId,
            YtDlpFormat.Video(quality),
            VideoTimeout,
            arguments,
            progress,
            cancellationToken
        );

        if (download.NoFile && download.Printed(LIVE_TAG) is LIVE_TRUE)
            return new RemoteFailure.Unavailable(LIVE_MESSAGE);

        if (download.Failed)
            return download.Failure;

        var video = download.Printed(INFO_TAG) is { } info
            ? ParseInfo(info, videoId)
            : Untitled(videoId);
        await KeepAsync(jobId, videoId, video, download.File, cancellationToken);
        return video;
    }

    private async ValueTask KeepAsync(
        JobId jobId,
        VideoId videoId,
        VideoInfo video,
        string path,
        CancellationToken cancellationToken
    )
    {
        var tracks = Directory.CreateDirectory(storage.Value.TracksDirectory(jobId));
        await File.WriteAllTextAsync(
            Path.Combine(tracks.FullName, INFO_FILE_NAME),
            JsonSerializer.Serialize(
                new VideoDocument(video.Title, video.Channel),
                VideoJson.Default.VideoDocument
            ),
            cancellationToken
        );
        storage.Value.KeepTrackFile(jobId, videoId, path);
    }

    private static VideoInfo Untitled(VideoId videoId) => new(videoId.Value, Channel: null);

    private static VideoInfo ParseInfo(string json, VideoId videoId)
    {
        try
        {
            var document = JsonSerializer.Deserialize(json, VideoJson.Default.VideoDocument);
            return string.IsNullOrWhiteSpace(document?.Title)
                ? Untitled(videoId)
                : new VideoInfo(document.Title, document.Channel);
        }
        catch (JsonException)
        {
            return Untitled(videoId);
        }
    }
}

internal sealed record VideoDocument(string Title, string? Channel);

/// <summary>
/// The JSON of <see cref="YtDlpVideoSource.INFO_FILE_NAME"/> and of the info line of yt-dlp.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(VideoDocument))]
internal sealed partial class VideoJson : JsonSerializerContext;
