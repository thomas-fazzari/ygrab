// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

public closed record JobWork
{
    /// <param name="EnrichmentFailure">Why the files lack the provider tags.</param>
    public sealed record Audio(
        JobRequest.Audio Request,
        JobRelease? Resolved,
        EnrichmentFailure? EnrichmentFailure
    ) : JobWork
    {
        private ImmutableArray<JobTrack> Tracks => Resolved?.Tracks ?? [];

        private VideoId? HeldTrackId => Tracks.IsEmpty ? null : Tracks[0].Track.VideoId;

        private BrowseId? AlbumId =>
            Resolved?.Release.BrowseId ?? (Request.Link as AlbumLink)?.BrowseId;

        internal override int PercentAt(double fraction) => Resolved?.PercentAt(fraction) ?? 0;

        internal override JobWork Retry(IReadOnlySet<VideoId> gone) =>
            this with
            {
                Resolved = Resolved?.Retry(gone),
                EnrichmentFailure = null,
            };

        internal bool Covers(MusicLink link) =>
            Request.Link is TrackLink ? TrackJobCovers(link) : AlbumJobCovers(link);

        internal bool Covers(Audio other) =>
            Request.Link is TrackLink
                ? other.Request.Link is TrackLink
                    && HeldTrackId is { } held
                    && held == other.HeldTrackId
                : AlbumId is { } album
                    && album == other.Resolved?.Release.BrowseId
                    && (
                        other.Request.Link is not TrackLink
                        || (other.HeldTrackId is { } track && Holds(track))
                    );

        private bool TrackJobCovers(MusicLink link) =>
            link is TrackLink track && (Request.Link == link || HeldTrackId == track.VideoId);

        private bool AlbumJobCovers(MusicLink link) =>
            link switch
            {
                TrackLink track => Holds(track.VideoId),
                AlbumLink album => Request.Link == link
                    || Resolved?.Release.BrowseId == album.BrowseId,
                AlbumPlaylistLink => Request.Link == link,
            };

        private bool Holds(VideoId videoId) =>
            Tracks.Any(track => track.Track.VideoId == videoId && !track.IsMissing);
    }

    /// <param name="Kept">The video file that yt-dlp kept, once the job downloaded it.</param>
    public sealed record Video(JobRequest.Video Request, VideoInfo? Kept) : JobWork
    {
        internal override int PercentAt(double fraction) =>
            Kept is null
                ? (int)(fraction * JobRelease.FINISHED_PERCENT)
                : JobRelease.FINISHED_PERCENT;

        internal override JobWork Retry(IReadOnlySet<VideoId> gone) =>
            gone.Contains(Request.VideoId) ? this with { Kept = null } : this;
    }

    internal static JobWork Start(JobRequest request) =>
        request switch
        {
            JobRequest.Audio audio => new Audio(audio, Resolved: null, EnrichmentFailure: null),
            JobRequest.Video video => new Video(video, Kept: null),
        };

    internal abstract int PercentAt(double fraction);

    internal abstract JobWork Retry(IReadOnlySet<VideoId> gone);
}
