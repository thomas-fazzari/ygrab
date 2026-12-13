// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Engine;
using YGrab.Engine.Jobs;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Engine;

public sealed class RetryJobTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_failed_job_queues_again_once_and_a_link_that_another_job_covers_is_refused()
    {
        var release = Samples.Release(2);
        var rig = new JobRig(release);
        var first = Samples.Downloading(release).Abort("broken", TestTime.Start);
        var second = Samples.Downloading(release).Abort("broken", TestTime.Start);
        rig.Jobs.Load([first, second]);
        rig.Store.Jobs[first.Id] = first;

        var retried = await rig.Retry.HandleAsync(
            new RetryJob.RetryJobRequest(first.Id),
            Cancellation
        );
        var again = await rig.Retry.HandleAsync(
            new RetryJob.RetryJobRequest(first.Id),
            Cancellation
        );
        var refused = await rig.Retry.HandleAsync(
            new RetryJob.RetryJobRequest(second.Id),
            Cancellation
        );

        retried.Value.Should().BeOfType<RetryJob.Retried>();
        again.Value.Should().BeOfType<RetryJob.NotRetryable>();
        refused.Value.Should().BeOfType<AlreadyGrabbed>().Which.Previous.Id.Should().Be(first.Id);
        rig.Jobs.Get(first.Id)!.State.Should().BeOfType<JobState.Queued>();
        rig.Store.Jobs[first.Id].State.Should().BeOfType<JobState.Queued>();
        rig.Jobs.Get(second.Id)!.State.Should().BeOfType<JobState.Failed>();
    }

    [Fact]
    public async Task A_retry_cancelled_after_the_job_is_queued_still_saves_it()
    {
        var release = Samples.Release(1);
        var rig = new JobRig(release);
        var failed = Samples.Downloading(release).Abort("broken", TestTime.Start);
        rig.Jobs.Load([failed]);
        rig.Store.Jobs[failed.Id] = failed;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        rig.Store.Saving = request.Cancel;

        var retried = await rig.Retry.HandleAsync(
            new RetryJob.RetryJobRequest(failed.Id),
            request.Token
        );

        retried.Value.Should().BeOfType<RetryJob.Retried>();
        rig.Store.Jobs[failed.Id].State.Should().BeOfType<JobState.Queued>();
    }

    [Fact]
    public async Task A_retry_downloads_again_only_the_done_tracks_whose_file_is_gone()
    {
        var release = Samples.Release(3);
        var rig = new JobRig(release);
        var failed = Samples
            .Downloading(release)
            .CompleteTrack()
            .CompleteTrack()
            .Abort("broken", TestTime.Start);
        rig.Jobs.Load([failed]);
        rig.Store.Jobs[failed.Id] = failed;
        rig.Audio.Kept.Add(Samples.Video("v1"));

        await rig.Retry.HandleAsync(new RetryJob.RetryJobRequest(failed.Id), Cancellation);

        Samples
            .TracksOf(rig.Jobs.Get(failed.Id)!)
            .Select(track => track.State)
            .Should()
            .Equal(TrackState.Done, TrackState.Pending, TrackState.Pending);
    }
}
