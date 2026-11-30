// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace YGrab.Engine;

internal static partial class HandlerLog
{
    internal const string CATEGORY = "YGrab.Engine.Handlers";

    [LoggerMessage(Level = LogLevel.Debug, Message = "{UseCase} ended with {Failure}")]
    internal static partial void UseCaseFailed(this ILogger logger, string useCase, string failure);
}
