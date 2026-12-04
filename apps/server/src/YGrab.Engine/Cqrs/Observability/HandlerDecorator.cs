// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Logging;
using YGrab.Engine.Diagnostics;

namespace YGrab.Engine;

/// <summary>
/// Wraps every handler. It traces the handler when a listener is attached, and it logs each
/// failure outcome at the debug level.
/// </summary>
internal sealed class HandlerDecorator<TRequest, TResponse>(
    IRequestHandler<TRequest, TResponse> inner,
    ILoggerFactory loggerFactory
) : IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly string _useCase = HandlerSpans.NameOf(typeof(TRequest));

    private readonly ILogger _logger = loggerFactory.CreateLogger(HandlerLog.CATEGORY);

    public async ValueTask<TResponse> HandleAsync(
        TRequest request,
        CancellationToken cancellationToken
    )
    {
        var response = YGrabTelemetry.Source.HasListeners()
            ? await HandlerSpans.TraceAsync(_useCase, () =>
                inner.HandleAsync(request, cancellationToken)
            )
            : await inner.HandleAsync(request, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Debug) && HandlerSpans.CaseOf(response) is Failure failure)
        {
            _logger.UseCaseFailed(_useCase, failure.GetType().Name);
        }

        return response;
    }
}
