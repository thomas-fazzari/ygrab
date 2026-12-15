// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.StartJob;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Unit.Features;

public sealed class JobRegistryTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_start_during_the_insert_of_the_same_link_is_refused()
    {
        var rig = new JobRig(Samples.Release(1));
        var request = new StartJobCommand(Samples.ALBUM_URL);
        Task<StartJobOutcome>? second = null;
        rig.Store.Inserting = () =>
        {
            rig.Store.Inserting = null;
            second = rig.Start.HandleAsync(request, Cancellation).AsTask();
        };

        var first = await rig.Start.HandleAsync(request, Cancellation);

        var started = first.Value.Should().BeOfType<Started>().Subject;
        (await second!)
            .Value.Should()
            .BeOfType<AlreadyGrabbed>()
            .Which.Previous.Id.Should()
            .Be(started.Id);
    }

    [Fact]
    public void The_list_keeps_every_live_job_and_only_the_jobs_that_finished_last()
    {
        var rig = new JobRig(Samples.Release(1));
        var later = TestTime.Start.AddMinutes(1);
        var queued = Samples.Queued(Samples.AlbumLink());
        var ready = Samples.Ready(Samples.Release(1));
        var failedFirst = Fail(Samples.Queued(Samples.AlbumLink(), now: later), later);
        var failedLast = Fail(Samples.Queued(Samples.AlbumLink()), later.AddMinutes(1));

        rig.Jobs.Load([queued, ready, failedFirst, failedLast]);

        rig.Jobs.List(1)
            .Select(job => job.Id)
            .Should()
            .BeEquivalentTo([queued.Id, ready.Id, failedLast.Id]);
    }

    private static Job Fail(Job queued, DateTimeOffset now) =>
        queued.Resume(now).Fail(new RemoteFailure.Unavailable("gone"), now);
}
