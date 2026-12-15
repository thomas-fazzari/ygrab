// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Reflection;
using Microsoft.Extensions.Http.Resilience;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Infrastructure.Integrations.Covers;
using YGrab.Server.Infrastructure.Integrations.Deezer;
using YGrab.Server.Infrastructure.Integrations.Lrclib;
using YGrab.Server.Infrastructure.Integrations.YtDlp;

namespace YGrab.Server.Infrastructure.Integrations;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddIntegrations()
        {
            services.AddSingleton<YtDlpRunner>();
            services.AddSingleton<IAudioSource, YtDlpAudioSource>();
            services.AddSingleton<IVideoSource, YtDlpVideoSource>();

            services.AddSingleton<ICoverSource, HttpCoverSource>();
            services
                .AddHttpClient(HttpCoverSource.CLIENT_NAME, client =>
                    client.MaxResponseContentBufferSize = HttpCoverSource.MAX_RESPONSE_BYTES
                )
                .AddStandardResilienceHandler(RetryExceptTooManyRequests);
            services.AddSingleton<IReleaseEnricher, DeezerEnricher>();
            services
                .AddHttpClient(DeezerEnricher.CLIENT_NAME, client =>
                {
                    client.BaseAddress = new Uri(DeezerEnricher.BASE_ADDRESS);
                    client.DefaultRequestHeaders.UserAgent.Add(
                        new ProductInfoHeaderValue(DeezerEnricher.USER_AGENT, productVersion: null)
                    );
                    client.MaxResponseContentBufferSize = DeezerEnricher.MAX_RESPONSE_BYTES;
                })
                .AddStandardResilienceHandler(RetryExceptTooManyRequests);
            services.AddSingleton<ILyricsSource, LrclibLyricsSource>();
            services
                .AddHttpClient(LrclibLyricsSource.CLIENT_NAME, client =>
                {
                    client.BaseAddress = new Uri(LrclibLyricsSource.BASE_ADDRESS);
                    client.DefaultRequestHeaders.UserAgent.Add(
                        new ProductInfoHeaderValue(
                            LrclibLyricsSource.USER_AGENT_PRODUCT,
                            ProductVersion()
                        )
                    );
                    client.DefaultRequestHeaders.UserAgent.Add(
                        new ProductInfoHeaderValue($"({LrclibLyricsSource.PROJECT_URL})")
                    );
                    client.DefaultRequestHeaders.Accept.Add(
                        new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json)
                    );
                    client.MaxResponseContentBufferSize = LrclibLyricsSource.MAX_RESPONSE_BYTES;
                })
                .AddStandardResilienceHandler(options =>
                {
                    RetryExceptTooManyRequests(options);
                    options.Retry.MaxRetryAttempts = LrclibLyricsSource.MAX_RETRIES;
                });
            return services;
        }
    }

    private static void RetryExceptTooManyRequests(HttpStandardResilienceOptions options) =>
        options.Retry.ShouldHandle = args =>
            ValueTask.FromResult(
                HttpClientResiliencePredicates.IsTransient(args.Outcome)
                    && args.Outcome.Result?.StatusCode is not HttpStatusCode.TooManyRequests
            );

    private static string? ProductVersion() =>
        typeof(DependencyInjection)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
}
