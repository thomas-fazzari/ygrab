// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts;
using YGrab.Contracts.Jobs;
using YGrab.Domain;
using YGrab.Server.Api.Common.Serialization;
using YGrab.Server.Api.Common.Streaming;
using YGrab.Server.Features;
using YGrab.Server.Features.Cooldown;
using YGrab.Server.Features.Cooldown.GetCooldown;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Features.Jobs.ListJobs;

namespace YGrab.Server.Api.Modules.Events.StreamEvents;

internal static class StreamEventsEndpoint
{
    internal static ServerSentEventsResult<string> Stream(
        ChangeFeed feed,
        IRequestHandler<ListJobsQuery, ListJobsOutcome> listJobs,
        IRequestHandler<GetCooldownQuery, Domain.Cooldown> getCooldown,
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
        IRequestHandler<ListJobsQuery, ListJobsOutcome> listJobs,
        IRequestHandler<GetCooldownQuery, Domain.Cooldown> getCooldown,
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
                new ListJobsQuery(ListJobsQuery.MAX_FINISHED_LIMIT),
                cancellationToken
            )
        ) switch
        {
            Listed listed => listed.Jobs,
            Invalid invalid => throw new InvalidOperationException(
                $"The snapshot limit is invalid: {invalid}"
            ),
            null => throw Unreachable.NullUnion(),
        };
        var cooldown = await getCooldown.HandleAsync(new GetCooldownQuery(), cancellationToken);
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
