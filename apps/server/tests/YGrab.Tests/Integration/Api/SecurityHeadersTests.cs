// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Net.Http.Headers;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Integration.Api;

public sealed class SecurityHeadersTests
{
    private static readonly string[] _headers =
    [
        HeaderNames.ContentSecurityPolicy,
        HeaderNames.XContentTypeOptions,
        HeaderNames.XFrameOptions,
        "Referrer-Policy",
        "Permissions-Policy",
        "Cross-Origin-Opener-Policy",
        "Cross-Origin-Resource-Policy",
    ];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_response_carries_the_security_headers_and_only_the_api_forbids_caching()
    {
        await using var factory = new HostFactory();
        using var client = factory.CreateBearerClient();

        var api = await client.GetAsync(HostFactory.JobsUrl, Cancellation);
        var page = await client.GetAsync(new Uri("/", UriKind.Relative), Cancellation);

        foreach (var response in new[] { api, page })
        {
            foreach (var header in _headers)
            {
                response
                    .Headers.GetValues(header)
                    .Should()
                    .ContainSingle()
                    .Which.Should()
                    .NotBeNullOrWhiteSpace();
            }
        }

        api.Headers.CacheControl!.NoStore.Should().BeTrue();
        page.Headers.CacheControl!.NoStore.Should().BeFalse();
    }
}
