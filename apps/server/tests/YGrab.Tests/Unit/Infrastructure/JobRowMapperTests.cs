// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Infrastructure.Persistence.Sqlite;

namespace YGrab.Tests.Unit.Infrastructure;

public sealed class JobRowMapperTests
{
    [Fact]
    public void A_row_with_half_a_release_or_columns_of_the_other_mode_does_not_load()
    {
        var row = JobRowMapper.ToRow(Samples.Downloading(Samples.Release(2)).Requeue());
        var video = JobRowMapper.ToRow(Samples.QueuedVideo());
        JobRow[] corrupt =
        [
            row with
            {
                Release = null,
            },
            row with
            {
                Tracks = null,
            },
            row with
            {
                VideoChannel = "Channel",
            },
            row with
            {
                VideoTitle = "Title",
            },
            video with
            {
                Release = row.Release,
                Tracks = row.Tracks,
            },
        ];

        foreach (var bad in corrupt)
        {
            FluentActions
                .Invoking(() => JobRowMapper.ToJob(bad))
                .Should()
                .Throw<InvalidOperationException>();
        }
    }
}
