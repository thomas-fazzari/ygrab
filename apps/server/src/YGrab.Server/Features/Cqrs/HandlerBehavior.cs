// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cqrs;

/// <summary>
/// Wraps every handler. It traces the handler when a listener is attached, and it logs each
/// failure outcome at the debug level.
/// </summary>
internal sealed class HandlerBehavior<TMessage, TResponse>(ILoggerFactory loggerFactory)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : notnull, IMessage
{
    private static readonly string _useCase = HandlerSpans.NameOf(typeof(TMessage));

    private readonly ILogger _logger = loggerFactory.CreateLogger(HandlerLog.CATEGORY);

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        var response = YGrabTelemetry.Source.HasListeners()
            ? await HandlerSpans.TraceAsync(_useCase, () => next(message, cancellationToken))
            : await next(message, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Debug) && HandlerSpans.CaseOf(response) is Failure failure)
        {
            _logger.UseCaseFailed(_useCase, failure.GetType().Name);
        }

        return response;
    }
}
