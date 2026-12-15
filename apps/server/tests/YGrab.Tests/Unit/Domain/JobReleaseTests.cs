// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Tests.Unit.Domain;

public sealed class JobReleaseTests
{
    [Fact]
    public void Tracks_of_another_count_video_or_number_do_not_restore()
    {
        var release = Samples.Release(2);
        var tracks = JobRelease.Start(release).Tracks;
        var last = tracks[1];
        ImmutableArray<JobTrack>[] mismatched =
        [
            JobRelease.Start(Samples.Release(1)).Tracks,
            tracks.SetItem(
                1,
                last with
                {
                    Track = last.Track with { VideoId = Samples.Video("v9") },
                }
            ),
            tracks.SetItem(1, last with { Track = last.Track with { Number = 3 } }),
        ];

        foreach (var stored in mismatched)
        {
            FluentActions
                .Invoking(() => JobRelease.Restore(release, stored))
                .Should()
                .Throw<InvalidOperationException>();
        }
    }
}
