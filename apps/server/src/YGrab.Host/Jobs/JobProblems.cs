// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Mvc;
using YGrab.Domain;
using YGrab.Engine;
using YGrab.Engine.Jobs;

namespace YGrab.Host.Jobs;

internal static class JobProblems
{
    internal const string PREVIOUS_ID_MEMBER = "previousId";

    public static ProblemHttpResult Validation(Invalid invalid) =>
        Problems.Validation(invalid.Field, MessageOf(invalid.Code));

    public static ProblemHttpResult AlreadyGrabbed(AlreadyGrabbed grabbed) =>
        TypedResults.Problem(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Type = Problems.TYPE_PREFIX + "already-grabbed",
                Title = "Already grabbed",
                Extensions = { [PREVIOUS_ID_MEMBER] = grabbed.Previous.Id.Value },
            }
        );

    private static string MessageOf(string code) =>
        code switch
        {
            MusicLink.INVALID_CODE => "Paste a YouTube Music album or track link.",
            VideoLink.INVALID_CODE =>
                "Video mode takes a link to one YouTube video. An album downloads as music.",
            ListJobs.FINISHED_LIMIT_CODE => "The finished limit is not between 1 and the maximum.",
            JobRequest.UNKNOWN_MODE_CODE => "The mode is not audio or video.",
            JobRequest.UNKNOWN_QUALITY_CODE => "The quality is not one of the video qualities.",
            _ => throw new InvalidOperationException($"The validation code {code} has no message."),
        };
}
