// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Configuration;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Infrastructure.Output;

namespace YGrab.Server.Infrastructure.Integrations.YtDlp;

/// <summary>
/// Runs one yt-dlp process per track.
/// </summary>
internal sealed class YtDlpAudioSource(YtDlpRunner runner, IOptions<StorageOptions> storage)
    : IAudioSource
{
    internal static readonly TimeSpan TrackTimeout = TimeSpan.FromMinutes(10);

    public bool IsDownloaded(JobId jobId, VideoId videoId)
    {
        ArgumentNullException.ThrowIfNull(videoId);

        return storage.Value.FindTrackFile(jobId, videoId) is not null;
    }

    public async ValueTask<AudioDownload> DownloadAsync(
        JobId jobId,
        VideoId videoId,
        Action<double> progress,
        CancellationToken cancellationToken
    )
    {
        using var download = await runner.DownloadAsync(
            jobId,
            videoId,
            YtDlpFormat.Audio,
            TrackTimeout,
            [],
            progress,
            cancellationToken
        );
        if (download.Failed)
            return download.Failure;

        storage.Value.KeepTrackFile(jobId, videoId, download.File);
        return new Downloaded();
    }
}
