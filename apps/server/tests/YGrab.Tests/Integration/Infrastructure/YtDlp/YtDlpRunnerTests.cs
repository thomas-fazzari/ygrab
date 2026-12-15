// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel;
using System.Runtime.Versioning;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YGrab.Domain;
using YGrab.Server.Configuration;
using YGrab.Server.Infrastructure.Configuration;
using YGrab.Server.Infrastructure.Integrations.YtDlp;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Integration.Infrastructure.YtDlp;

public sealed class YtDlpRunnerTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly JobId _jobId = new(Guid.NewGuid());

    public void Dispose() => _temp.Dispose();

    private StorageOptions Storage => new() { DataDirectory = _temp.FullName };

    private string Work => Storage.WorkDirectory(_jobId);

    [Fact(Timeout = 10_000)]
    public async Task A_run_leaves_no_copy_of_the_cookies_in_the_work_folder()
    {
        var cookies = await WriteCookiesAsync();
        // true exits with 0 whatever the arguments
        var runner = Runner(new YtDlpOptions { Executable = "true", CookiesFile = cookies });

        using var download = await DownloadAsync(runner, [], TestContext.Current.CancellationToken);

        download.NoFile.Should().BeTrue();
        Directory.EnumerateFiles(Work).Should().BeEmpty();
    }

    [Fact(Timeout = 10_000)]
    public async Task A_process_that_does_not_start_leaves_no_copy_of_the_cookies()
    {
        var cookies = await WriteCookiesAsync();
        var runner = Runner(
            new YtDlpOptions { Executable = "ygrab-missing-executable", CookiesFile = cookies }
        );

        var run = () => DownloadAsync(runner, [], TestContext.Current.CancellationToken).AsTask();

        await run.Should().ThrowAsync<Win32Exception>();
        Directory.Exists(Work).Should().BeFalse();
    }

    [Fact(Timeout = 10_000)]
    [UnsupportedOSPlatform("windows")]
    public async Task The_caller_arguments_the_cookies_copy_and_the_video_id_reach_yt_dlp()
    {
        var cookies = await WriteCookiesAsync();
        var script = await WriteScriptAsync(
            """
            printf 'arguments %s\n' "$*"
            while [ "$#" -gt 0 ] && [ "$1" != --cookies ]; do shift; done
            printf 'cookies %s\n' "$(cat "$2")"
            """
        );
        var runner = Runner(new YtDlpOptions { Executable = script, CookiesFile = cookies });

        using var download = await DownloadAsync(
            runner,
            ["--embed-metadata"],
            TestContext.Current.CancellationToken
        );

        download
            .Printed("arguments")
            .Should()
            .EndWith(
                string.Join(
                    ' ',
                    [
                        .. YtDlpFormat.Audio.Arguments,
                        "--embed-metadata",
                        "--cookies",
                        Path.Combine(Work, YtDlpRunner.COOKIES_COPY_NAME),
                        "--",
                        "v1",
                    ]
                )
            );
        download
            .Printed("cookies")
            .Should()
            .Be(await File.ReadAllTextAsync(cookies, TestContext.Current.CancellationToken));
    }

    [Fact(Timeout = 10_000)]
    [UnsupportedOSPlatform("windows")]
    public async Task An_error_keeps_its_reason_after_a_carriage_return_and_before_a_warning()
    {
        var script = await WriteScriptAsync(
            """
            printf 'ERROR: \r[download] Got error: HTTP Error 503: Service Unavailable. Giving up after 10 retries\n' >&2
            printf 'WARNING: [youtube] v1: Retrying\n' >&2
            exit 1
            """
        );
        var runner = Runner(new YtDlpOptions { Executable = script });

        using var download = await DownloadAsync(runner, [], TestContext.Current.CancellationToken);

        download
            .Failure.Should()
            .Be(
                new RemoteFailure.Transient(
                    "HTTP Error 503: Service Unavailable. Giving up after 10 retries"
                )
            );
    }

    [UnsupportedOSPlatform("windows")]
    private async Task<string> WriteScriptAsync(string body)
    {
        var script = Path.Combine(_temp.FullName, "yt-dlp");
        await File.WriteAllTextAsync(
            script,
            "#!/bin/sh\n" + body,
            TestContext.Current.CancellationToken
        );
        File.SetUnixFileMode(
            script,
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        );
        return script;
    }

    private async Task<string> WriteCookiesAsync()
    {
        var cookies = Path.Combine(_temp.FullName, "cookies.txt");
        await File.WriteAllTextAsync(
            cookies,
            "# Netscape HTTP Cookie File",
            TestContext.Current.CancellationToken
        );
        return cookies;
    }

    private ValueTask<YtDlpDownload> DownloadAsync(
        YtDlpRunner runner,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken
    ) =>
        runner.DownloadAsync(
            _jobId,
            Samples.Video("v1"),
            YtDlpFormat.Audio,
            TimeSpan.FromMinutes(1),
            arguments,
            _ => { },
            cancellationToken
        );

    private YtDlpRunner Runner(YtDlpOptions settings)
    {
        using var services = new ServiceCollection()
            .Configure<YtDlpOptions>(options =>
            {
                options.Executable = settings.Executable;
                options.CookiesFile = settings.CookiesFile;
            })
            .BuildServiceProvider();
        var options = new LastValidOptions<YtDlpOptions>(
            services.GetRequiredService<IOptionsMonitor<YtDlpOptions>>(),
            NullLogger<LastValidOptions<YtDlpOptions>>.Instance
        );
        return new YtDlpRunner(
            options,
            Options.Create(Storage),
            TimeProvider.System,
            FakeMeterFactory.Instance,
            NullLogger<YtDlpRunner>.Instance
        );
    }
}
