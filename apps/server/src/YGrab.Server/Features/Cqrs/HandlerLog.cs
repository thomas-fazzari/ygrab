// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cqrs;

internal static partial class HandlerLog
{
    internal const string CATEGORY = "YGrab.Server.Features.Cqrs";

    [LoggerMessage(Level = LogLevel.Debug, Message = "{UseCase} ended with {Failure}")]
    internal static partial void UseCaseFailed(this ILogger logger, string useCase, string failure);
}
