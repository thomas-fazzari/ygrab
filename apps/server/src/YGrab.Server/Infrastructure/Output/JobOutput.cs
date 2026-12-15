// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.IO.Compression;
using YGrab.Domain;
using YGrab.Server.Configuration;
using YGrab.Server.Features.Jobs;

namespace YGrab.Server.Infrastructure.Output;

/// <summary>
/// Builds the file of a job, with the tags that <see cref="TrackTagger"/> writes.
/// </summary>
/// <remarks>
/// <para>
/// The tags are written in place in the tracks folder, and the packaged file is written under a
/// temporary name and moved, so a run that a crash interrupted can run again.
/// </para>
/// <para>
/// The packaged file has a fixed name on disk. The name that the browser saves comes from the
/// release and is only kept in the job. The folder and the entry names inside a zip follow
/// <see cref="ReleaseNaming"/>.
/// </para>
/// <para>
/// A video job writes no tags, since yt-dlp embedded them. Its file moves from the tracks folder
/// to the output folder, and a repeated run finds it there.
/// </para>
/// <para>
/// Jobs run one at a time, which the global ATL settings need.
/// </para>
/// </remarks>
internal sealed class JobOutput(IOptions<StorageOptions> storage) : IJobOutput
{
    internal const string COVER_FILE_NAME = "cover.jpg";

    private const string TEMPORARY_EXTENSION = ".tmp";
    private const string ZIP_EXTENSION = ".zip";
    private const string ALBUM_FILE_BASE_NAME = "package";
    private const string TRACK_FILE_BASE_NAME = "track";

    public async ValueTask<PackagedFile> PackageAudioAsync(
        JobId jobId,
        AudioPackage package,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(package);

        var sources = package.Tracks.Select(track => Tag(jobId, package, track)).ToList();
        var name =
            package.Layout is AudioLayout.Track
                ? ReleaseNaming.SingleName(package.Tracks[0], Path.GetExtension(sources[0]))
                : ReleaseNaming.AlbumName(package.Release) + ZIP_EXTENSION;
        Directory.CreateDirectory(storage.Value.OutputDirectory(jobId));
        var path = PathOf(jobId, name);
        var temporary = path + TEMPORARY_EXTENSION;

        // A crash can leave a temporary file, which a zip cannot overwrite
        File.Delete(temporary);

        if (package.Layout is AudioLayout.Track)
            File.Copy(sources[0], temporary);
        else
            await WriteAlbumAsync(temporary, package, sources, cancellationToken);

        File.Move(temporary, path, overwrite: true);
        return Packaged(jobId, name);
    }

    public PackagedFile PackageVideo(JobId jobId, VideoId videoId, VideoInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);

        var output = Directory.CreateDirectory(storage.Value.OutputDirectory(jobId)).FullName;
        var source = storage.Value.FindTrackFile(jobId, videoId);
        if (source is null)
        {
            // An earlier run moved the file before it crashed
            var packaged = Directory
                .EnumerateFiles(output, $"{TRACK_FILE_BASE_NAME}.*")
                .FirstOrDefault()
                ?? throw new FileNotFoundException($"Job {jobId} has no video file.");
            return Packaged(
                jobId,
                ReleaseNaming.VideoName(videoId, info, Path.GetExtension(packaged))
            );
        }

        var extension = Path.GetExtension(source);
        File.Move(source, Path.Combine(output, TRACK_FILE_BASE_NAME + extension), overwrite: true);
        return Packaged(jobId, ReleaseNaming.VideoName(videoId, info, extension));
    }

    public string? FindFile(JobId jobId, string fileName)
    {
        var path = Path.GetFullPath(PathOf(jobId, fileName));
        return File.Exists(path) ? path : null;
    }

    public string PathOf(JobId jobId, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        var baseName = string.Equals(extension, ZIP_EXTENSION, StringComparison.Ordinal)
            ? ALBUM_FILE_BASE_NAME
            : TRACK_FILE_BASE_NAME;
        return Path.Combine(storage.Value.OutputDirectory(jobId), baseName + extension);
    }

    public void Delete(JobId jobId)
    {
        var directory = storage.Value.JobDirectory(jobId);
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    private PackagedFile Packaged(JobId jobId, string name) =>
        new(name, new FileInfo(PathOf(jobId, name)).Length);

    private string Tag(JobId jobId, AudioPackage package, ReleaseTrack track)
    {
        var source = TrackFile(jobId, track);
        TrackTagger.Write(
            source,
            package.Release,
            track,
            package.Cover,
            package.Details,
            package.Lyrics.GetValueOrDefault(track.Number)
        );
        return source;
    }

    private static async Task WriteAlbumAsync(
        string temporary,
        AudioPackage package,
        IReadOnlyList<string> sources,
        CancellationToken cancellationToken
    )
    {
        var folder = ReleaseNaming.AlbumName(package.Release);
        await using var zip = await ZipFile.OpenAsync(
            temporary,
            ZipArchiveMode.Create,
            cancellationToken
        );
        foreach (var (track, source) in package.Tracks.Zip(sources))
        {
            var entry = $"{folder}/{ReleaseNaming.EntryName(track, Path.GetExtension(source))}";
            // Audio streams are already compressed
            await zip.CreateEntryFromFileAsync(
                source,
                entry,
                CompressionLevel.NoCompression,
                cancellationToken
            );
        }

        if (package.Cover is not { } cover)
            return;

        var coverEntry = zip.CreateEntry(
            $"{folder}/{COVER_FILE_NAME}",
            CompressionLevel.NoCompression
        );
        await using var stream = await coverEntry.OpenAsync(cancellationToken);
        await stream.WriteAsync(cover.Jpeg, cancellationToken);
    }

    private string TrackFile(JobId jobId, ReleaseTrack track) =>
        storage.Value.FindTrackFile(jobId, track.VideoId)
        ?? throw new FileNotFoundException($"Job {jobId} has no file for track {track.Number}.");
}
