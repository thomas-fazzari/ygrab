// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Tests.Fakes;

namespace YGrab.Tests.Engine;

public sealed class JobRegistryTests
{
    [Fact]
    public void An_empty_registry_loads_and_the_list_gives_the_newest_jobs_first()
    {
        var rig = new JobRig(Samples.Release(1));
        var later = TestTime.Start.AddMinutes(1);
        var oldest = Samples.Queued(Samples.AlbumLink());
        var first = Samples.Queued(Samples.AlbumLink(), now: later);
        var second = Samples.Queued(Samples.AlbumLink(), now: later);

        rig.Jobs.Load([]);
        var empty = rig.Jobs.List(10);
        rig.Jobs.Load([oldest, first, second]);

        empty.Should().BeEmpty();
        rig.Jobs.List(2)
            .Select(job => job.Id)
            .Should()
            .Equal(new[] { first.Id, second.Id }.OrderDescending());
    }
}
