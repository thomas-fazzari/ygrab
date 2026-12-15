// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;
using YGrab.Contracts.Jobs;
using YGrab.Domain;
using YGrab.Server.Features.Cqrs;
using YGrab.Server.Features.Jobs.StartJob;

namespace YGrab.Server.Api.Modules.Jobs.StartJob;

internal static class StartJobEndpoint
{
    internal static async Task<Results<Created<StartedJobDto>, ProblemHttpResult>> HandleAsync(
        StartJobRequest request,
        IRequestHandler<StartJobCommand, StartJobOutcome> handler,
        CancellationToken cancellationToken
    )
    {
        var command = new StartJobCommand(
            request.Link,
            request.Force,
            ToDomain(request.Mode),
            ToDomain(request.Quality)
        );
        return await handler.HandleAsync(command, cancellationToken) switch
        {
            Started started => TypedResults.Created(
                $"/api/jobs/{started.Id.Value}",
                new StartedJobDto(started.Id.Value)
            ),
            Invalid invalid => JobProblems.Validation(invalid),
            AlreadyGrabbed grabbed => JobProblems.AlreadyGrabbed(grabbed),
            null => throw Unreachable.NullUnion(),
        };
    }

    private static JobMode ToDomain(JobModeCode mode) =>
        mode switch
        {
            JobModeCode.Audio => JobMode.Audio,
            JobModeCode.Video => JobMode.Video,
            _ => throw UnknownCode(mode),
        };

    private static VideoQuality ToDomain(VideoQualityCode quality) =>
        quality switch
        {
            VideoQualityCode.P720 => VideoQuality.P720,
            VideoQualityCode.P1080 => VideoQuality.P1080,
            VideoQualityCode.P1440 => VideoQuality.P1440,
            VideoQualityCode.P2160 => VideoQuality.P2160,
            VideoQualityCode.Best => VideoQuality.Best,
            VideoQualityCode.Audio => VideoQuality.Audio,
            _ => throw UnknownCode(quality),
        };

    private static InvalidOperationException UnknownCode<T>(T value)
        where T : struct, Enum => new($"The {typeof(T).Name} value {value} has no code.");
}
