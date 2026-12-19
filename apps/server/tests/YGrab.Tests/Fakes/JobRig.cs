// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using YGrab.Domain;
using YGrab.Server.Features;
using YGrab.Server.Features.Cooldown;
using YGrab.Server.Features.Cooldown.EndCooldown;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Features.Jobs.AdvanceJobs;
using YGrab.Server.Features.Jobs.ExpireJobs;
using YGrab.Server.Features.Jobs.MoveJob;
using YGrab.Server.Features.Jobs.RemoveJob;
using YGrab.Server.Features.Jobs.RestoreJobs;
using YGrab.Server.Features.Jobs.RetryJob;
using YGrab.Server.Features.Jobs.StartJob;

namespace YGrab.Tests.Fakes;

/// <summary>
/// The feature handlers wired to the fakes, with a fixed seed for the pauses.
/// </summary>
internal sealed class JobRig
{
    private const int SEED = 1;

    public JobRig(Release release)
    {
        var feed = new ChangeFeed();
        Jobs = new JobRegistry(feed, Store);
        Cooldown = new CooldownHolder(feed, Store);
        var signal = new JobSignal();
        var activeStep = new ActiveStep();
        Catalog = new FakeCatalog(release);
        Start = new StartJobHandler(Jobs, signal, Time);
        Restore = new RestoreJobsHandler(Jobs, Cooldown, Store, signal);
        var removal = new JobRemoval(Jobs, activeStep, Store, Output, signal);
        Remove = new RemoveJobHandler(removal);
        Expire = new ExpireJobsHandler(
            Jobs,
            Output,
            removal,
            Time,
            NullLogger<ExpireJobsHandler>.Instance
        );
        Retry = new RetryJobHandler(Jobs, Audio, Videos, signal);
        Move = new MoveJobHandler(Jobs);
        EndCooldown = new EndCooldownHandler(Cooldown, signal, Time);
        Advance = new AdvanceJobsHandler(
            Jobs,
            Cooldown,
            activeStep,
            Catalog,
            Audio,
            Videos,
            new FakeCoverSource(),
            Enricher,
            Lyrics,
            Output,
            new Random(SEED),
            Time,
            new JobMetrics(FakeMeterFactory.Instance, Jobs, Cooldown, Time),
            NullLogger<AdvanceJobsHandler>.Instance
        );
    }

    public FakeTimeProvider Time { get; } = new(TestTime.Start);

    public InMemoryJobStore Store { get; } = new();

    public FakeAudioSource Audio { get; } = new();

    public FakeVideoSource Videos { get; } = new();

    public FakeCatalog Catalog { get; }

    public FakeReleaseEnricher Enricher { get; } = new();

    public FakeLyricsSource Lyrics { get; } = new();

    public FakeJobOutput Output { get; } = new();

    public JobRegistry Jobs { get; }

    public CooldownHolder Cooldown { get; }

    public ICommandHandler<StartJobCommand, StartJobOutcome> Start { get; }

    public ICommandHandler<RestoreJobsCommand, Done> Restore { get; }

    public ICommandHandler<ExpireJobsCommand, Done> Expire { get; }

    public ICommandHandler<RemoveJobCommand, RemoveJobOutcome> Remove { get; }

    public ICommandHandler<RetryJobCommand, RetryJobOutcome> Retry { get; }

    public ICommandHandler<MoveJobCommand, MoveJobOutcome> Move { get; }

    public ICommandHandler<EndCooldownCommand, Done> EndCooldown { get; }

    public ICommandHandler<AdvanceJobsCommand, AdvanceJobsOutcome> Advance { get; }

    public async ValueTask<AdvanceJobsOutcome> AdvanceAsync(int steps)
    {
        AdvanceJobsOutcome outcome = default;
        for (var step = 0; step < steps; step++)
        {
            outcome = await Advance.Handle(
                new AdvanceJobsCommand(),
                TestContext.Current.CancellationToken
            );
        }

        return outcome;
    }
}
