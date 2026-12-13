// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using YGrab.Contracts;
using YGrab.Contracts.Jobs;
using YGrab.Domain;
using YGrab.Engine;
using YGrab.Engine.Jobs;
using YGrab.Host.Jobs;

namespace YGrab.Host.Events;

internal static class EventsEndpoints
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapEvents()
        {
            endpoints.MapGet("/events", Stream);
            return endpoints;
        }
    }

    private static ServerSentEventsResult<string> Stream(
        ChangeFeed feed,
        IRequestHandler<ListJobs.ListJobsRequest, ListJobs.ListJobsOutcome> listJobs,
        IRequestHandler<GetCooldown.GetCooldownRequest, Cooldown> getCooldown,
        IRetentionSource retention,
        IHostApplicationLifetime lifetime,
        TimeProvider timeProvider,
        HttpResponse response,
        CancellationToken cancellationToken
    ) =>
        TypedResults.ServerSentEvents(
            RelayAsync(
                feed,
                listJobs,
                getCooldown,
                retention,
                lifetime,
                timeProvider,
                response,
                cancellationToken
            )
        );

    // Subscribes before the headers flush and the snapshot read, so a client misses no change
    // and sees one twice at worst
    private static async IAsyncEnumerable<SseItem<string>> RelayAsync(
        ChangeFeed feed,
        IRequestHandler<ListJobs.ListJobsRequest, ListJobs.ListJobsOutcome> listJobs,
        IRequestHandler<GetCooldown.GetCooldownRequest, Cooldown> getCooldown,
        IRetentionSource retention,
        IHostApplicationLifetime lifetime,
        TimeProvider timeProvider,
        HttpResponse response,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        using var subscription = feed.Subscribe();
        // Ending the subscription ends the stream, so the host does not wait for the client
        await using var stop = lifetime.ApplicationStopping.Register(subscription.Dispose);
        await EventStream.OpenAsync(response, cancellationToken);

        var jobs = (
            await listJobs.HandleAsync(
                new ListJobs.ListJobsRequest(ListJobs.MAX_FINISHED_LIMIT),
                cancellationToken
            )
        ) switch
        {
            ListJobs.Listed listed => listed.Jobs,
            Invalid invalid => throw new InvalidOperationException(
                $"The snapshot limit is invalid: {invalid}"
            ),
            null => throw Unreachable.NullUnion(),
        };
        var cooldown = await getCooldown.HandleAsync(
            new GetCooldown.GetCooldownRequest(),
            cancellationToken
        );
        yield return new SseItem<string>(
            JsonSerializer.Serialize(
                new SnapshotDto(
                    ImmutableArray.CreateRange(jobs, job => job.ToDto(retention.Current)),
                    cooldown.ToDto()
                ),
                ApiJsonContext.Default.SnapshotDto
            ),
            EventNames.SNAPSHOT
        );

        await foreach (
            var item in EventStream.FollowAsync(
                subscription.Reader,
                change => ToItem(change, retention.Current),
                response,
                timeProvider,
                cancellationToken
            )
        )
        {
            yield return item;
        }
    }

    private static SseItem<string> ToItem(Change change, Retention retention) =>
        change switch
        {
            JobChanged changed => new(
                JsonSerializer.Serialize(
                    changed.Job.ToDto(retention),
                    ApiJsonContext.Default.JobDto
                ),
                EventNames.JOB
            ),
            JobRemoved removed => new(
                JsonSerializer.Serialize(
                    new JobRemovedDto(removed.Id.Value),
                    ApiJsonContext.Default.JobRemovedDto
                ),
                EventNames.JOB_REMOVED
            ),
            CooldownChanged changed => new(
                JsonSerializer.Serialize(
                    changed.Cooldown.ToDto(),
                    ApiJsonContext.Default.CooldownDto
                ),
                EventNames.COOLDOWN
            ),
        };
}
