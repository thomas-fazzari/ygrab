// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Tests.Unit.Domain;

public sealed class RetentionTests
{
    [Fact]
    public void A_skipped_job_never_expires()
    {
        var retention = new Retention(
            TimeSpan.FromDays(1),
            TimeSpan.FromDays(1),
            TimeSpan.FromDays(7)
        );
        var skipped = Samples
            .Queued(Samples.AlbumLink())
            .Resume(TestTime.Start)
            .Skip(Samples.NewJobId(), TestTime.Start);

        retention.ExpiresAt(skipped).Should().BeNull();
    }
}
