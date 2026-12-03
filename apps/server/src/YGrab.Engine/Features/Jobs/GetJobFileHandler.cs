// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <param name="Name">The file name that the browser saves.</param>
public sealed record JobFile(string Path, string Name);

public static class GetJobFile
{
    public sealed record GetJobFileRequest(JobId Id) : IQuery<GetJobFileOutcome>;

    /// <summary>
    /// The job has no file yet.
    /// </summary>
    public sealed record NotReady : Failure;

    /// <summary>
    /// The file of the job is deleted.
    /// </summary>
    public sealed record Expired : Failure;

    public readonly union GetJobFileOutcome(JobFile, NotFound, NotReady, Expired);

    internal sealed class Handler(JobRegistry jobs, IJobOutput output)
        : IRequestHandler<GetJobFileRequest, GetJobFileOutcome>
    {
        public ValueTask<GetJobFileOutcome> HandleAsync(
            GetJobFileRequest request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return ValueTask.FromResult(Find(request.Id));
        }

        private GetJobFileOutcome Find(JobId id) =>
            jobs.Get(id) switch
            {
                null => new NotFound(),
                { State: JobState.Expired } => new Expired(),
                { State: JobState.Failed or JobState.Skipped } => new NotFound(),
                { State: JobState.WithFile { FileName: var name } } => File(id, name),
                _ => new NotReady(),
            };

        private GetJobFileOutcome File(JobId id, string name) =>
            output.FindFile(id, name) is { } path ? new JobFile(path, name) : new Expired();
    }
}
