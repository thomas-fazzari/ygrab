// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Jobs;

namespace YGrab.Tests.Fakes;

internal sealed class FakeJobOutput : IJobOutput
{
    public const string FILE_NAME = "album.zip";
    public const long FILE_SIZE = 1024;

    public List<JobId> Deleted { get; } = [];

    public HashSet<JobId> FailingDeletes { get; } = [];

    public List<ReleaseDetails?> Packaged { get; } = [];

    public Action<JobId>? Deleting { get; set; }

    public ValueTask<PackagedFile> PackageAudioAsync(
        JobId jobId,
        AudioPackage package,
        CancellationToken cancellationToken
    )
    {
        Packaged.Add(package.Details);
        return ValueTask.FromResult(new PackagedFile(FILE_NAME, FILE_SIZE));
    }

    public PackagedFile PackageVideo(JobId jobId, VideoId videoId, VideoInfo info) =>
        new(FILE_NAME, FILE_SIZE);

    public string? FindFile(JobId jobId, string fileName) => $"/jobs/{jobId.Value:N}/{fileName}";

    public void Delete(JobId jobId)
    {
        Deleting?.Invoke(jobId);
        if (FailingDeletes.Contains(jobId))
            throw new IOException("The folder is locked.");

        Deleted.Add(jobId);
    }
}
