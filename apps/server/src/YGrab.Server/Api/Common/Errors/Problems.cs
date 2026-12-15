// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http.HttpResults;

namespace YGrab.Server.Api.Common.Errors;

internal static class Problems
{
    internal const string TYPE_PREFIX = "/problems/";

    public static ProblemHttpResult Of(int statusCode, string slug, string title) =>
        TypedResults.Problem(statusCode: statusCode, title: title, type: TYPE_PREFIX + slug);

    public static ProblemHttpResult NotFound() =>
        Of(StatusCodes.Status404NotFound, "not-found", "Not found");

    public static ProblemHttpResult Validation(string field, string message) =>
        TypedResults.Problem(
            new HttpValidationProblemDetails(
                new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    [JsonNamingPolicy.CamelCase.ConvertName(field)] = [message],
                }
            )
            {
                Status = StatusCodes.Status400BadRequest,
                Type = TYPE_PREFIX + "validation",
                Title = "Validation failed",
            }
        );
}
