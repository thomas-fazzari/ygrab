// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Diagnostics;

public static class YGrabTelemetry
{
    public const string NAME = "YGrab";

    /// <summary>
    /// The tag name from the OpenTelemetry semantic conventions.
    /// </summary>
    public const string ERROR_TYPE_TAG = "error.type";

    public static ActivitySource Source { get; } = new(NAME);

    public static void MarkFailed(Activity? activity, string errorType)
    {
        activity?.SetTag(ERROR_TYPE_TAG, errorType);
        activity?.SetStatus(ActivityStatusCode.Error);
    }

    public static string ErrorType(RemoteFailure failure) =>
        failure switch
        {
            RemoteFailure.RateLimited => "rate_limited",
            RemoteFailure.Transient => "transient",
            RemoteFailure.Unavailable => "unavailable",
        };
}
