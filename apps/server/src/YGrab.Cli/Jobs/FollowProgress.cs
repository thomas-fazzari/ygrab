// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Immutable;
using Spectre.Console;
using YGrab.Cli.Api;
using YGrab.Contracts.Jobs;

namespace YGrab.Cli.Jobs;

/// <summary>
/// Shows one progress bar per job while the host works on it.
/// </summary>
internal static class FollowProgress
{
    private const int FULL_PERCENT = 100;

    /// <summary>
    /// Follows the jobs until each one is finished or gone, then concludes each finished one.
    /// </summary>
    /// <returns>The highest exit code of the stream, of a removed job and of <paramref name="conclude"/>.</returns>
    public static async Task<int> UntilFinishedAsync(
        Reporter reporter,
        ApiClient api,
        IReadOnlyList<Guid> ids,
        Func<JobDto, Task<int>> conclude,
        CancellationToken cancellationToken
    )
    {
        var watched = new WatchedJobs(ids);
        var followed = await FollowAsync(reporter.Output, api, watched, cancellationToken);
        if (!followed.TryGetValue(out _, out var failure))
            return reporter.Report(failure);

        var exit = ExitCodes.OK;
        foreach (var id in ids.Distinct())
        {
            exit = Math.Max(
                exit,
                watched.FinishedJob(id) is { } job
                    ? await conclude(job)
                    : reporter.Fail($"{JobIds.Short(id)} was removed")
            );
        }

        return exit;
    }

    /// <summary>
    /// Shows every unfinished job until the token is cancelled or the stream is lost.
    /// </summary>
    public static Task<ApiResult<None>> AllAsync(
        IAnsiConsole console,
        ApiClient api,
        CancellationToken cancellationToken
    ) => FollowAsync(console, api, new AllJobs(), cancellationToken);

    private static async Task<ApiResult<None>> FollowAsync(
        IAnsiConsole console,
        ApiClient api,
        IFollowedJobs followed,
        CancellationToken cancellationToken
    )
    {
        var result = ApiResult<None>.Ok(default);
        await console
            .Progress()
            .Columns(
                new TaskDescriptionColumn { Alignment = Justify.Left },
                new ProgressBarColumn(),
                new PercentageColumn()
            )
            .StartAsync(async context =>
            {
                var bars = new Bars(context, followed.StartsBar);
                await foreach (var update in JobEvents.SubscribeAsync(api, cancellationToken))
                {
                    if (
                        await ApplyAsync(api, bars, followed, update, cancellationToken) is { } lost
                    )
                    {
                        result = ApiResult<None>.Fail(lost);
                        return;
                    }

                    if (followed.AllSettled)
                        return;
                }
            });
        return result;
    }

    private static async Task<ApiFailure?> ApplyAsync(
        ApiClient api,
        Bars bars,
        IFollowedJobs followed,
        JobUpdate update,
        CancellationToken cancellationToken
    )
    {
        switch (update)
        {
            case JobUpdate.Snapshot(var jobs):
                foreach (var job in jobs)
                {
                    Show(bars, followed, job);
                }

                return await LookUpMissingAsync(api, bars, followed, jobs, cancellationToken);
            case JobUpdate.Changed(var job):
                Show(bars, followed, job);
                break;
            case JobUpdate.Removed(var id):
                Remove(bars, followed, id);
                break;
            case JobUpdate.Lost(var failure):
                return failure;
        }

        return null;
    }

    private static async Task<ApiFailure?> LookUpMissingAsync(
        ApiClient api,
        Bars bars,
        IFollowedJobs followed,
        ImmutableArray<JobDto> listed,
        CancellationToken cancellationToken
    )
    {
        foreach (var id in followed.Missing(listed))
        {
            var found = await api.GetJobAsync(id, cancellationToken);
            if (found.TryGetValue(out var job, out var failure))
            {
                Show(bars, followed, job);
                continue;
            }

            if (!failure.IsNotFound)
                return failure;

            Remove(bars, followed, id);
        }

        return null;
    }

    private static void Show(Bars bars, IFollowedJobs followed, JobDto job)
    {
        bars.Show(job);
        followed.Record(job);
    }

    private static void Remove(Bars bars, IFollowedJobs followed, Guid id)
    {
        bars.Stop(id);
        followed.Remove(id);
    }

    private interface IFollowedJobs
    {
        bool AllSettled { get; }

        bool StartsBar(JobDto job);

        void Record(JobDto job);

        void Remove(Guid id);

        IReadOnlyList<Guid> Missing(ImmutableArray<JobDto> listed);
    }

    private sealed class AllJobs : IFollowedJobs
    {
        public bool AllSettled => false;

        public bool StartsBar(JobDto job) => job.FinishedAt is null;

        public void Record(JobDto job) { }

        public void Remove(Guid id) { }

        public IReadOnlyList<Guid> Missing(ImmutableArray<JobDto> listed) => [];
    }

    private sealed class WatchedJobs(IReadOnlyList<Guid> ids) : IFollowedJobs
    {
        private readonly Dictionary<Guid, JobDto> _finished = [];
        private readonly HashSet<Guid> _gone = [];

        public JobDto? FinishedJob(Guid id) => _finished.GetValueOrDefault(id);

        public bool AllSettled => ids.All(IsSettled);

        public bool StartsBar(JobDto job) => ids.Contains(job.Id);

        public void Record(JobDto job)
        {
            if (job.FinishedAt is null || !ids.Contains(job.Id))
                return;

            _finished[job.Id] = job;
        }

        public void Remove(Guid id) => _gone.Add(id);

        public IReadOnlyList<Guid> Missing(ImmutableArray<JobDto> listed) =>
            [.. ids.Except(listed.Select(job => job.Id)).Where(id => !IsSettled(id))];

        private bool IsSettled(Guid id) => _finished.ContainsKey(id) || _gone.Contains(id);
    }

    private sealed class Bars(ProgressContext context, Func<JobDto, bool> startsBar)
    {
        private readonly Dictionary<Guid, ProgressTask> _bars = [];

        public void Show(JobDto job)
        {
            if (!_bars.TryGetValue(job.Id, out var bar))
            {
                if (!startsBar(job))
                    return;

                bar = context.AddTask(JobView.Progress(job), maxValue: FULL_PERCENT);
                _bars[job.Id] = bar;
            }

            bar.Description = JobView.Progress(job);
            bar.Value = job.Percent;
            if (job.FinishedAt is not null)
                bar.StopTask();
        }

        public void Stop(Guid id)
        {
            if (_bars.TryGetValue(id, out var bar))
                bar.StopTask();
        }
    }
}
