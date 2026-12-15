// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.StartJob;

/// <summary>
/// The audio mode takes a YouTube Music album or track link, and the video mode takes a link to
/// one YouTube video.
/// </summary>
/// <remarks>
/// The request has only flat fields, so it can be the body of a REST call.
/// </remarks>
internal sealed class StartJobHandler(JobRegistry jobs, JobSignal signal, TimeProvider timeProvider)
    : IRequestHandler<StartJobCommand, StartJobOutcome>
{
    public async ValueTask<StartJobOutcome> HandleAsync(
        StartJobCommand request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Uri.TryCreate(request.Link.Trim(), UriKind.Absolute, out var url))
        {
            return new Invalid(
                nameof(StartJobCommand.Link),
                JobRequest.InvalidLinkCode(request.Mode)
            );
        }

        return JobRequest.Parse(url, request.Mode, request.Quality) switch
        {
            JobRequest parsed => await StartAsync(url, parsed, request.Force, cancellationToken),
            ValidationError error => new Invalid(
                error.Field ?? nameof(StartJobCommand.Link),
                error.Code
            ),
            null => throw Unreachable.NullUnion(),
        };
    }

    private async ValueTask<StartJobOutcome> StartAsync(
        Uri url,
        JobRequest request,
        bool force,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var job = Job.Create(
            new JobId(Guid.CreateVersion7(now)),
            url,
            request,
            force,
            jobs.NextRank(),
            now
        );
        if (await jobs.AdmitAsync(job, cancellationToken) is { } previous)
            return new AlreadyGrabbed(previous);

        signal.Ring();
        return new Started(job.Id);
    }
}
