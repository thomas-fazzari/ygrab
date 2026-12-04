// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// Builds the file that the user downloads from the files of a job.
/// </summary>
public interface IJobOutput
{
    /// <summary>
    /// Packages the done tracks as a tagged audio file for a track link or a zip for an album.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A video job moves its kept file to the output without a copy.
    /// </para>
    /// <para>
    /// Packaging the same job again gives the same result, tags and lyrics included.
    /// </para>
    /// </remarks>
    /// <param name="details">The provider details, or null for the YouTube Music tags only.</param>
    /// <param name="lyrics">The lyrics by <see cref="ReleaseTrack.Number"/>, without the tracks that have none.</param>
    ValueTask<PackagedFile> PackageAsync(
        Job job,
        Cover? cover,
        ReleaseDetails? details,
        IReadOnlyDictionary<int, TrackLyrics> lyrics,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// The full path of the packaged file on disk, or null when the file is gone.
    /// </summary>
    /// <param name="fileName">The <see cref="PackagedFile.Name"/> that <see cref="PackageAsync"/> returned.</param>
    string? FindFile(JobId jobId, string fileName);

    void Delete(JobId jobId);
}

/// <param name="Name">The name that the browser saves, not the name on disk.</param>
/// <param name="Size">The size in bytes.</param>
public sealed record PackagedFile(string Name, long Size);
