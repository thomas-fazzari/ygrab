// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using YGrab.Server.Api.Modules.Auth;
using YGrab.Server.Api.Modules.Diagnostics.GetStatus;
using YGrab.Server.Api.Modules.Diagnostics.StreamLogs;
using YGrab.Server.Features;

namespace YGrab.Server.Api.Modules.Diagnostics;

internal static class DependencyInjection
{
    private const string ENDPOINT_KEY = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private const string SERVICE_NAME_KEY = "OTEL_SERVICE_NAME";
    private const string DEFAULT_SERVICE_NAME = "ygrab";

    private const string HTTP_CLIENT_SOURCE = "System.Net.Http";

    private static readonly string[] _meters =
    [
        YGrabTelemetry.NAME,
        HTTP_CLIENT_SOURCE,
        "System.Runtime",
        "Microsoft.AspNetCore.Hosting",
        "Polly",
    ];

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Keeps the log lines of the server for the log stream.
        /// </summary>
        /// <remarks>
        /// The <c>Logging:Diagnostics:LogLevel</c> section sets the levels it keeps.
        /// </remarks>
        public IServiceCollection AddYGrabDiagnostics()
        {
            services.AddSingleton<LogBuffer>();
            services.AddSingleton<ILoggerProvider>(provider =>
                provider.GetRequiredService<LogBuffer>()
            );
            services.AddLogging(logging =>
                logging.AddFilter<LogBuffer>(TokenFile.LogCategory, LogLevel.None)
            );
            return services;
        }

        /// <summary>
        /// Sends the traces, the metrics and the logs over OTLP when an endpoint is set.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The standard <c>OTEL_*</c> variables configure the export.
        /// </para>
        /// <para>
        /// The traces hold the job steps and the calls that they make. The requests that the server
        /// answers have no span.
        /// </para>
        /// <para>
        /// No outgoing call carries a trace header.
        /// </para>
        /// </remarks>
        public IServiceCollection AddYGrabTelemetry(IConfiguration configuration)
        {
            if (string.IsNullOrWhiteSpace(configuration[ENDPOINT_KEY]))
                return services;

            DistributedContextPropagator.Current =
                DistributedContextPropagator.CreateNoOutputPropagator();
            services
                .AddOpenTelemetry()
                .ConfigureResource(resource =>
                    resource.AddService(
                        configuration[SERVICE_NAME_KEY] ?? DEFAULT_SERVICE_NAME,
                        autoGenerateServiceInstanceId: false
                    )
                )
                .WithTracing(tracing => tracing.AddSource(YGrabTelemetry.NAME, HTTP_CLIENT_SOURCE))
                .WithMetrics(metrics => metrics.AddMeter(_meters))
                .WithLogging(configureBuilder: null, configureOptions: logging =>
                    logging.IncludeFormattedMessage = true
                )
                .UseOtlpExporter();
            services.AddLogging(logging =>
                logging.AddFilter<OpenTelemetryLoggerProvider>(TokenFile.LogCategory, LogLevel.None)
            );
            return services;
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapDiagnostics()
        {
            endpoints.MapGet("/status", GetStatusEndpoint.HandleAsync);
            endpoints.MapGet("/logs", StreamLogsEndpoint.Stream);
            return endpoints;
        }
    }
}
