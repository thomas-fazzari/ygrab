// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.GetJobFile;

internal sealed class GetJobFileHandler(JobRegistry jobs, IJobOutput output)
    : IRequestHandler<GetJobFileQuery, GetJobFileOutcome>
{
    public ValueTask<GetJobFileOutcome> HandleAsync(
        GetJobFileQuery request,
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
