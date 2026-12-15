// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Runtime.CompilerServices;

namespace YGrab.Server.Features.Cqrs;

/// <summary>
/// Runs a handler in a span named after its use case, tagged with the case of its outcome.
/// </summary>
internal static class HandlerSpans
{
    private const string OUTCOME_TAG = "ygrab.outcome";

    public static string NameOf(Type message) =>
        message.Namespace is { } slice
            ? slice[(slice.LastIndexOf('.', StringComparison.Ordinal) + 1)..]
            : message.Name;

    // An async method restores Activity.Current for its caller, so the span starts in one
    public static async ValueTask<T> TraceAsync<T>(string name, Func<ValueTask<T>> handle)
    {
        using var activity = YGrabTelemetry.Source.StartActivity(name);
        try
        {
            var outcome = await handle();
            Record(activity, outcome);
            return outcome;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            YGrabTelemetry.MarkFailed(activity, exception.GetType().FullName ?? "exception");
            throw;
        }
    }

    /// <returns>The case of a union outcome, or the outcome itself.</returns>
    public static object? CaseOf(object? outcome) =>
        outcome is IUnion union ? union.Value : outcome;

    private static void Record(Activity? activity, object? outcome)
    {
        if (activity is null)
            return;

        var value = CaseOf(outcome);
        activity.SetTag(OUTCOME_TAG, value?.GetType().Name);
        if (value is Failure)
            YGrabTelemetry.MarkFailed(activity, value.GetType().Name);
    }
}
