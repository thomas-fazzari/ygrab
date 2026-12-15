// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.Metrics;
using YGrab.Domain;
using YGrab.Server.Configuration;
using YGrab.Server.Features;
using YGrab.Server.Infrastructure.Configuration;

namespace YGrab.Server.Infrastructure.Integrations.YtDlp;

/// <summary>
/// Runs one yt-dlp process for one video and classifies its failure.
/// </summary>
/// <remarks>
/// <para>
/// Every download goes through it, so the rate-limit arguments exist once. It adds them to the
/// arguments of the caller.
/// </para>
/// <para>
/// yt-dlp writes its cookie jar back on exit, so it gets a copy of the cookies file in the work
/// folder. The copy holds a signed-in YouTube session, so every run deletes it, even one whose
/// process does not start.
/// </para>
/// <para>
/// A full disk throws an <see cref="IOException"/> and gives no failure, since a retry would
/// download the same data again and fail again.
/// </para>
/// <para>
/// The page and API calls that yt-dlp retries, or that YouTube rate-limits, count in
/// <c>ygrab.ytdlp.warnings</c>. <c>--quiet</c> hides the retries of the file download.
/// </para>
/// </remarks>
internal sealed partial class YtDlpRunner(
    LastValidOptions<YtDlpOptions> options,
    IOptions<StorageOptions> storage,
    TimeProvider timeProvider,
    IMeterFactory meterFactory,
    ILogger<YtDlpRunner> logger
)
{
    private const string FILE_TAG = "file";

    internal const string COOKIES_COPY_NAME = "cookies.txt";
    private const string DISK_FULL_MESSAGE = "No space left on device";

    // The rate-limit arguments of yt-dlp. Change them only for a reason that comes from YouTube
    private const string SLEEP_REQUESTS_SECONDS = "1";
    private const string RETRIES = "10";
    private const string FRAGMENT_RETRIES = "10";
    private const string EXTRACTOR_RETRIES = "3";
    private const string RETRY_SLEEP = "exp=1:30";

    private const string VIDEO_ID_TAG = "ygrab.video.id";

    private readonly Counter<long> _warnings = meterFactory
        .Create(YGrabTelemetry.NAME)
        .CreateCounter<long>(
            "ygrab.ytdlp.warnings",
            unit: "{warning}",
            description: "The page and API calls that yt-dlp retries or that YouTube rate-limits."
        );

    public async ValueTask<YtDlpDownload> DownloadAsync(
        JobId jobId,
        VideoId videoId,
        YtDlpFormat format,
        TimeSpan timeout,
        IReadOnlyList<string> arguments,
        Action<double> progress,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(videoId);
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(progress);

        var work = storage.Value.WorkDirectory(jobId);
        if (Directory.Exists(work))
            Directory.Delete(work, recursive: true);

        Directory.CreateDirectory(work);

        var printed = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var failure = await RunAsync(
                work,
                videoId,
                timeout,
                [.. format.Arguments, .. arguments],
                line =>
                {
                    if (format.TryParseProgress(line, out var fraction))
                    {
                        progress(fraction);
                        return;
                    }

                    var (tag, value) = Split(line);
                    printed[tag] = value;
                },
                cancellationToken
            );
            return new YtDlpDownload(
                this,
                work,
                failure,
                printed.GetValueOrDefault(FILE_TAG),
                printed
            );
        }
        catch
        {
            DeleteWork(work);
            throw;
        }
    }

    /// <remarks>
    /// The next run empties the folder anyway, so a failed delete is only logged.
    /// </remarks>
    internal void DeleteWork(string work)
    {
        try
        {
            if (Directory.Exists(work))
                Directory.Delete(work, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWorkNotDeleted(work, exception);
        }
    }

    private static (string Tag, string Value) Split(string line)
    {
        var space = line.IndexOf(' ', StringComparison.Ordinal);
        return space < 0 ? (line, string.Empty) : (line[..space], line[(space + 1)..]);
    }

    private async ValueTask<RemoteFailure?> RunAsync(
        string work,
        VideoId videoId,
        TimeSpan timeout,
        IReadOnlyList<string> arguments,
        Action<string> onLine,
        CancellationToken cancellationToken
    )
    {
        using var activity = YGrabTelemetry.Source.StartActivity("yt-dlp");
        activity?.SetTag(VIDEO_ID_TAG, videoId.Value);
        try
        {
            var failure = await RunProcessAsync(
                work,
                videoId,
                timeout,
                arguments,
                onLine,
                cancellationToken
            );
            if (failure is not null)
                YGrabTelemetry.MarkFailed(activity, YGrabTelemetry.ErrorType(failure));

            return failure;
        }
        finally
        {
            File.Delete(Path.Combine(work, COOKIES_COPY_NAME));
        }
    }

    private async ValueTask<RemoteFailure?> RunProcessAsync(
        string work,
        VideoId videoId,
        TimeSpan timeout,
        IReadOnlyList<string> arguments,
        Action<string> onLine,
        CancellationToken cancellationToken
    )
    {
        using var timeoutSource = new CancellationTokenSource(timeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutSource.Token
        );
        using var process = Process.Start(StartInfo(work, videoId, arguments))!;
        var error = ReadErrorAsync(process.StandardError);
        try
        {
            while (await process.StandardOutput.ReadLineAsync(linked.Token) is { } line)
            {
                onLine(line);
            }

            await process.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException)
            when (timeoutSource.IsCancellationRequested
                && !cancellationToken.IsCancellationRequested
            )
        {
            await StopAsync(process);
            return new RemoteFailure.Transient(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The download took longer than {timeout.TotalMinutes:0} minutes."
                )
            );
        }
        catch
        {
            await StopAsync(process);
            throw;
        }

        if (process.ExitCode == 0)
            return null;

        var lastError = await error;
        if (lastError?.Contains(DISK_FULL_MESSAGE, StringComparison.Ordinal) == true)
            throw new IOException(lastError);

        var failure = YtDlpErrors.Classify(lastError);
        LogRunFailed(videoId.Value, process.ExitCode, failure);
        return failure;
    }

    private ProcessStartInfo StartInfo(
        string directory,
        VideoId videoId,
        IReadOnlyList<string> arguments
    )
    {
        var settings = options.Current;
        var info = new ProcessStartInfo(settings.Executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        string[] common =
        [
            "--ignore-config",
            "--no-plugin-dirs",
            "--no-playlist",
            "--no-simulate",
            "--quiet",
            "--progress",
            "--newline",
            "--sleep-requests",
            SLEEP_REQUESTS_SECONDS,
            "--retries",
            RETRIES,
            "--fragment-retries",
            FRAGMENT_RETRIES,
            "--extractor-retries",
            EXTRACTOR_RETRIES,
            "--retry-sleep",
            RETRY_SLEEP,
            "--retry-sleep",
            $"extractor:{RETRY_SLEEP}",
            "--retry-sleep",
            $"fragment:{RETRY_SLEEP}",
            "--output",
            Path.Combine(directory, $"{videoId.Value}.%(ext)s"),
            "--print",
            $"after_move:{FILE_TAG} %(filepath)s",
        ];
        foreach (var argument in common.Concat(arguments))
        {
            info.ArgumentList.Add(argument);
        }

        if (settings.CookiesFile is { } cookies)
        {
            var copy = Path.Combine(directory, COOKIES_COPY_NAME);
            File.Copy(cookies, copy);
            info.ArgumentList.Add("--cookies");
            info.ArgumentList.Add(copy);
        }

        info.ArgumentList.Add("--");
        info.ArgumentList.Add(videoId.Value);
        return info;
    }

    private void CountWarning(RemoteFailure cause) =>
        _warnings.Add(
            1,
            new KeyValuePair<string, object?>(
                YGrabTelemetry.ERROR_TYPE_TAG,
                YGrabTelemetry.ErrorType(cause)
            )
        );

    // Waits so that no killed yt-dlp or ffmpeg still writes into the work folder
    private static async ValueTask StopAsync(Process process)
    {
        process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync(CancellationToken.None);
    }

    /// <returns>The last error line of yt-dlp, without its prefix.</returns>
    private async Task<string?> ReadErrorAsync(StreamReader reader)
    {
        const string ERROR_PREFIX = "ERROR: ";

        string? error = null;
        // The stream ends with the process, which the caller kills on any failure
        while (await reader.ReadLineAsync(CancellationToken.None) is { } line)
        {
            // yt-dlp starts some errors with "\r", which ends the line after the prefix
            if (error is not null && string.IsNullOrWhiteSpace(error))
                error = line;

            if (line.StartsWith(ERROR_PREFIX, StringComparison.Ordinal))
                error = line[ERROR_PREFIX.Length..];
            else if (YtDlpErrors.WarningCause(line) is { } cause)
                CountWarning(cause);
        }

        return error;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "yt-dlp failed on {VideoId} with exit code {ExitCode}: {Failure}"
    )]
    private partial void LogRunFailed(string videoId, int exitCode, RemoteFailure failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not delete the work folder {Work}")]
    private partial void LogWorkNotDeleted(string work, Exception exception);
}
