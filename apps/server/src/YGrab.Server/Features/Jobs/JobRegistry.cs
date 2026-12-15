// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Features.Jobs;

/// <summary>
/// Every job in memory, finished ones included.
/// </summary>
/// <remarks>
/// <para>
/// Each change swaps the map and publishes under one lock, so the changes of a job keep their
/// order.
/// </para>
/// <para>
/// The store write runs after the lock, since no lock covers I/O. It reads the job when it runs,
/// so the store ends with the newest job.
/// </para>
/// <para>
/// A failed save keeps the change in memory, and the next save of the job writes it.
/// </para>
/// </remarks>
internal sealed class JobRegistry(ChangeFeed feed, IJobStore store)
{
    private readonly Lock _lock = new();
    private ImmutableDictionary<JobId, Job> _jobs = [];
    private ImmutableList<Job> _admitting = [];
    private ImmutableHashSet<JobId> _reserved = [];
    private long _lastRank;

    public Job? Get(JobId id) => Volatile.Read(ref _jobs).GetValueOrDefault(id);

    /// <returns>The newest other job that covers the job, or null when the job forces its link.</returns>
    public Job? FindCover(Job job) => FindCover(job, other => other.Covers(job.Request));

    public Job? FindResolvedCover(Job resolved) =>
        FindCover(resolved, other => other.Covers(resolved));

    public IEnumerable<Job> All() => Volatile.Read(ref _jobs).Values;

    public Job? Active() => Volatile.Read(ref _jobs).Values.FirstOrDefault(job => job.IsActive);

    public Job? NextQueued() => Queued().FirstOrDefault();

    public IEnumerable<Job> Queued() =>
        Volatile.Read(ref _jobs).Values.Where(job => job.State is JobState.Queued).InRunOrder();

    /// <returns>A rank above every rank given or loaded so far.</returns>
    public double NextRank() => Interlocked.Increment(ref _lastRank);

    /// <summary>
    /// Lists every live job and the <paramref name="finishedLimit"/> other jobs that finished last, ordered by creation, newest first.
    /// </summary>
    public ImmutableArray<Job> List(int finishedLimit)
    {
        var jobs = Volatile.Read(ref _jobs).Values;
        var history = jobs.Where(job => !job.IsLive)
            .OrderByDescending(job => job.FinishedAt)
            .ThenByDescending(job => job.Id)
            .Take(finishedLimit);
        return
        [
            .. jobs.Where(job => job.IsLive)
                .Concat(history)
                .OrderByDescending(job => job.CreatedAt)
                .ThenByDescending(job => job.Id),
        ];
    }

    public void Load(ImmutableArray<Job> jobs)
    {
        lock (_lock)
        {
            _jobs = jobs.ToImmutableDictionary(job => job.Id);
            var last = jobs.IsEmpty ? 0 : jobs.Max(job => job.QueueRank);
            Interlocked.Exchange(ref _lastRank, (long)Math.Ceiling(last));
        }
    }

    /// <returns>The job that covers the job, or null when the job is added.</returns>
    public async ValueTask<Job?> AdmitAsync(Job job, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (FindCover(job) is { } previous)
                return previous;

            _admitting = _admitting.Add(job);
        }

        try
        {
            await store.InsertAsync(job, cancellationToken);
            Add(job);
            return null;
        }
        finally
        {
            lock (_lock)
                _admitting = _admitting.Remove(job);
        }
    }

    /// <returns>False when the job changed since the caller read it, or is reserved already.</returns>
    public bool TryReserve(Job job)
    {
        lock (_lock)
        {
            if (_reserved.Contains(job.Id) || Get(job.Id) != job)
                return false;

            _reserved = _reserved.Add(job.Id);
            return true;
        }
    }

    public void Unreserve(JobId id)
    {
        lock (_lock)
            _reserved = _reserved.Remove(id);
    }

    public bool IsReserved(JobId id) => Volatile.Read(ref _reserved).Contains(id);

    /// <summary>
    /// Runs the change under the lock, so a registry read inside it sees no concurrent change.
    /// </summary>
    /// <returns>The job after the change, or null when the job is gone.</returns>
    public Job? Update(JobId id, Func<Job, Job> change) => Apply(id, change).Job;

    /// <summary>
    /// Like <see cref="Update"/>, then stores the job when it differs.
    /// </summary>
    public async ValueTask<Job?> UpdateAsync(
        JobId id,
        Func<Job, Job> change,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (updated, changed) = Apply(id, change);
        if (changed)
            await store.SaveAsync(() => Get(id), CancellationToken.None);

        return updated;
    }

    /// <returns>The removed job, or null when the job is gone.</returns>
    public Job? Remove(JobId id)
    {
        lock (_lock)
        {
            if (!_jobs.TryGetValue(id, out var job))
                return null;

            _jobs = _jobs.Remove(id);
            feed.Publish(new JobRemoved(id));
            return job;
        }
    }

    private Job? FindCover(Job job, Func<Job, bool> covers) =>
        job.Force
            ? null
            : Volatile
                .Read(ref _jobs)
                .Values.Concat(Volatile.Read(ref _admitting))
                .Where(other => other.Id != job.Id && covers(other))
                .OrderByDescending(other => other.CreatedAt)
                .FirstOrDefault();

    private (Job? Job, bool Changed) Apply(JobId id, Func<Job, Job> change)
    {
        lock (_lock)
        {
            if (!_jobs.TryGetValue(id, out var job))
                return (null, false);

            var updated = change(job);
            if (updated == job)
                return (job, false);

            _jobs = _jobs.SetItem(id, updated);
            feed.Publish(new JobChanged(updated));
            return (updated, true);
        }
    }

    private void Add(Job job)
    {
        lock (_lock)
        {
            _jobs = _jobs.Add(job.Id, job);
            feed.Publish(new JobChanged(job));
        }
    }
}
