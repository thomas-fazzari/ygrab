// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Engine;
using YGrab.Engine.Jobs;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Engine;

public sealed class JobRegistryTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_start_during_the_insert_of_the_same_link_is_refused()
    {
        var rig = new JobRig(Samples.Release(1));
        var request = new StartJob.StartJobRequest(Samples.ALBUM_URL);
        Task<StartJob.StartJobOutcome>? second = null;
        rig.Store.Inserting = () =>
        {
            rig.Store.Inserting = null;
            second = rig.Start.HandleAsync(request, Cancellation).AsTask();
        };

        var first = await rig.Start.HandleAsync(request, Cancellation);

        var started = first.Value.Should().BeOfType<StartJob.Started>().Subject;
        (await second!)
            .Value.Should()
            .BeOfType<AlreadyGrabbed>()
            .Which.Previous.Id.Should()
            .Be(started.Id);
    }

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
