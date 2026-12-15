// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Infrastructure.Integrations.YtDlp;

internal sealed class YtDlpFormat
{
    // drc formats have their dynamic range compressed
    private const string AUDIO_FORMAT = "ba[format_id!*=drc]/ba";
    private const string VIDEO_FORMAT = "bv*+ba[format_id!*=drc]/bv*+ba/b";
    private const string MERGE_FORMATS = "mp4/mkv";
    private const string REMUX_FORMATS = "mp4>mp4/mkv";

    // res is the smaller dimension of the video, also for a short
    private const string SORT_P720 = "res:720,fps,ext";
    private const string SORT_P1080 = "res:1080,fps,ext";
    private const string SORT_P1440 = "res:1440,fps,ext";
    private const string SORT_P2160 = "res:2160,fps,ext";
    private const string SORT_BEST = "res,fps,ext";

    private readonly ProgressParser _parseProgress;

    private YtDlpFormat(
        IReadOnlyList<string> streams,
        string progressTemplate,
        ProgressParser parseProgress
    )
    {
        Arguments = [.. streams, "--progress-template", progressTemplate];
        _parseProgress = parseProgress;
    }

    private delegate bool ProgressParser(string line, out double fraction);

    /// <summary>
    /// The best audio stream as it is: Opus or AAC (.m4a).
    /// </summary>
    public static YtDlpFormat Audio { get; } =
        new(
            ["--format", AUDIO_FORMAT, "--extract-audio"],
            YtDlpProgress.AUDIO_TEMPLATE,
            YtDlpProgress.TryParseAudio
        );

    public ImmutableArray<string> Arguments { get; }

    public static YtDlpFormat Video(VideoQuality quality) =>
        quality is VideoQuality.Audio
            ? Audio
            : new(
                [
                    "--format",
                    VIDEO_FORMAT,
                    "--format-sort",
                    FormatSort(quality),
                    "--merge-output-format",
                    MERGE_FORMATS,
                    "--remux-video",
                    REMUX_FORMATS,
                ],
                YtDlpProgress.VIDEO_TEMPLATE,
                YtDlpProgress.TryParseVideo
            );

    public bool TryParseProgress(string line, out double fraction) =>
        _parseProgress(line, out fraction);

    private static string FormatSort(VideoQuality quality) =>
        quality switch
        {
            VideoQuality.P720 => SORT_P720,
            VideoQuality.P1080 => SORT_P1080,
            VideoQuality.P1440 => SORT_P1440,
            VideoQuality.P2160 => SORT_P2160,
            VideoQuality.Best => SORT_BEST,
            _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, message: null),
        };
}
