// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Concurrent;

namespace YGrab.Server.Features;

public closed record Change;

/// <summary>
/// Hands each change to every subscriber, with no replay and no waiting.
/// </summary>
public sealed class ChangeFeed
{
    internal const int SUBSCRIBER_CAPACITY = 1024;

    private readonly ConcurrentDictionary<Subscription, byte> _subscribers = new();

    public void Publish(Change change)
    {
        ArgumentNullException.ThrowIfNull(change);

        foreach (var (subscriber, _) in _subscribers)
        {
            if (!subscriber.TryWrite(change))
                subscriber.Dispose();
        }
    }

    /// <summary>
    /// A full queue ends the subscription once the reader drains it.
    /// </summary>
    public Subscription Subscribe()
    {
        var subscription = new Subscription(
            this,
            Channel.CreateBounded<Change>(
                new BoundedChannelOptions(SUBSCRIBER_CAPACITY)
                {
                    SingleReader = true,
                    FullMode = BoundedChannelFullMode.Wait,
                }
            )
        );
        _subscribers.TryAdd(subscription, 0);
        return subscription;
    }

    public sealed class Subscription : IDisposable
    {
        private readonly ChangeFeed _feed;
        private readonly Channel<Change> _channel;

        internal Subscription(ChangeFeed feed, Channel<Change> channel)
        {
            _feed = feed;
            _channel = channel;
        }

        /// <summary>
        /// Completes once the subscription ends and its queue is empty.
        /// </summary>
        public ChannelReader<Change> Reader => _channel.Reader;

        public void Dispose()
        {
            _feed._subscribers.TryRemove(this, out _);
            _channel.Writer.TryComplete();
        }

        internal bool TryWrite(Change change) => _channel.Writer.TryWrite(change);
    }
}
