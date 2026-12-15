// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Features.Jobs;

/// <summary>
/// Builds the file that the user downloads from the files of a job.
/// </summary>
public interface IJobOutput
{
    /// <summary>
    /// Tags the tracks and packages them as one audio file or a zip.
    /// </summary>
    /// <remarks>
    /// Packaging the same tracks again gives the same result, tags and lyrics included.
    /// </remarks>
    ValueTask<PackagedFile> PackageAudioAsync(
        JobId jobId,
        AudioPackage package,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Moves the kept video file to the output without a copy.
    /// </summary>
    /// <remarks>
    /// Packaging the same video again after the move gives the same result.
    /// </remarks>
    PackagedFile PackageVideo(JobId jobId, VideoId videoId, VideoInfo info);

    /// <summary>
    /// The full path of the packaged file on disk, or null when the file is gone.
    /// </summary>
    /// <param name="fileName">The <see cref="PackagedFile.Name"/> that packaging returned.</param>
    string? FindFile(JobId jobId, string fileName);

    void Delete(JobId jobId);
}

/// <param name="Tracks">The done tracks, in release order.</param>
/// <param name="Details">The provider details, or null for the YouTube Music tags only.</param>
/// <param name="Lyrics">The lyrics by <see cref="ReleaseTrack.Number"/>, without the tracks that have none.</param>
public sealed record AudioPackage(
    Release Release,
    ImmutableArray<ReleaseTrack> Tracks,
    AudioLayout Layout,
    Cover? Cover,
    ReleaseDetails? Details,
    ImmutableDictionary<int, TrackLyrics> Lyrics
);

public enum AudioLayout
{
    /// <summary>
    /// One tagged audio file, for a track link.
    /// </summary>
    Track = 0,

    /// <summary>
    /// A zip with a folder of tagged tracks and the cover, if any.
    /// </summary>
    Album = 1,
}

/// <param name="Name">The name that the browser saves, not the name on disk.</param>
/// <param name="Size">The size in bytes.</param>
public sealed record PackagedFile(string Name, long Size);
