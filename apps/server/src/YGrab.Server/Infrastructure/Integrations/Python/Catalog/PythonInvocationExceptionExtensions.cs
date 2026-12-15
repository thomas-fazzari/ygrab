// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using CSnakes.Runtime;
using YGrab.Domain;

namespace YGrab.Server.Infrastructure.Integrations.Python.Catalog;

internal static class PythonInvocationExceptionExtensions
{
    internal const string RATE_LIMITED_ERROR_NAME = "RateLimitedError";
    internal const string TRANSIENT_ERROR_NAME = "TransientError";
    internal const string UNAVAILABLE_ERROR_NAME = "UnavailableError";

    extension(PythonInvocationException exception)
    {
        internal string Reason => exception.InnerException?.Message ?? exception.Message;

        /// <summary>Maps an error that a YGrab Python module raises to a remote failure.</summary>
        internal RemoteFailure? ToRemoteFailure() =>
            exception.PythonExceptionType switch
            {
                RATE_LIMITED_ERROR_NAME => new RemoteFailure.RateLimited(exception.Reason),
                TRANSIENT_ERROR_NAME => new RemoteFailure.Transient(exception.Reason),
                UNAVAILABLE_ERROR_NAME => new RemoteFailure.Unavailable(exception.Reason),
                _ => null,
            };
    }
}
