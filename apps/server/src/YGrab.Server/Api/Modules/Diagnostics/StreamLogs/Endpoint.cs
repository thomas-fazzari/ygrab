// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts;
using YGrab.Contracts.Diagnostics;
using YGrab.Server.Api.Common.Streaming;

namespace YGrab.Server.Api.Modules.Diagnostics.StreamLogs;

internal static class StreamLogsEndpoint
{
    internal static ServerSentEventsResult<string> Stream(
        LogBuffer buffer,
        IHostApplicationLifetime lifetime,
        TimeProvider timeProvider,
        HttpResponse response,
        CancellationToken cancellationToken
    ) =>
        TypedResults.ServerSentEvents(
            RelayAsync(buffer, lifetime, timeProvider, response, cancellationToken)
        );

    private static async IAsyncEnumerable<SseItem<string>> RelayAsync(
        LogBuffer buffer,
        IHostApplicationLifetime lifetime,
        TimeProvider timeProvider,
        HttpResponse response,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        using var subscription = buffer.Subscribe();
        // Ending the subscription ends the stream, so the host does not wait for the client
        await using var stop = lifetime.ApplicationStopping.Register(subscription.Dispose);
        await EventStream.OpenAsync(response, cancellationToken);

        yield return new SseItem<string>(
            JsonSerializer.Serialize(
                subscription.Backlog,
                ApiJsonContext.Default.ImmutableArrayLogEntryDto
            ),
            LogEventNames.SNAPSHOT
        );

        await foreach (
            var item in EventStream.FollowAsync(
                subscription.Reader,
                entry => new SseItem<string>(
                    JsonSerializer.Serialize(entry, ApiJsonContext.Default.LogEntryDto),
                    LogEventNames.ENTRY
                ),
                response,
                timeProvider,
                cancellationToken
            )
        )
        {
            yield return item;
        }
    }
}
