// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Infrastructure.Jobs;

namespace YGrab.Tests.Infrastructure;

public sealed class JobRowMapperTests
{
    [Fact]
    public void A_row_with_half_a_release_or_a_channel_without_a_title_does_not_load()
    {
        var row = JobRowMapper.ToRow(Samples.Downloading(Samples.Release(2)).Requeue());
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
